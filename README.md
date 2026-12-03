# PriceWise

**Search once, compare prices across online stores.**

When you want to buy something online, the first question is *"where is it cheapest?"*, and answering it means
searching Amazon, Flipkart, Croma and others one by one. PriceWise searches them all at once, recognises the
same product across stores even when each store words it differently, and highlights the best deal.

> Status: backend complete (demo data). Angular frontend coming next.

## Features

- One search across multiple stores, queried **in parallel**
- **Product matching**: groups listings like `Apple iPhone 15 (128 GB) - Black` and `APPLE iPhone 15 (Black, 128 GB)`
  into one product, while keeping `128 GB` vs `256 GB` and `Galaxy S24` vs `Galaxy S24 Ultra` apart
- Best deal, savings between cheapest and dearest store, discount vs MRP, average rating
- Sort by relevance, price or rating
- **Resilient**: an 8-second timeout per store, and one failing store never breaks a search
- **Caching**: repeated searches are served from cache for 1 hour (keeps free API quotas safe)
- Rate limiting (30 searches/minute per user), health check, OpenAPI docs with Swagger UI

## Tech stack

| Layer | Tech |
|---|---|
| API | ASP.NET Core Web API with controllers, .NET 10 |
| Architecture | Clean architecture (Domain, Application, Infrastructure, Api) with MVC-style controllers in the Api layer |
| Database | MongoDB (optional; in-memory store when not configured) |
| Cache | `IDistributedCache` (in-memory now, Redis-ready) |
| Tests | xUnit v3 |
| DevOps | Docker (multi-stage), docker-compose, Git |
| Hosting (planned, $0) | API on Render, MongoDB Atlas M0, frontend on Netlify |

## Architecture

```
GET /api/search?q=iphone 15
        │
        ▼
  SearchController (validation, rate limiting)
        │
        ▼
  SearchService ──► cache hit? ──► return cached result
        │ miss
        ├──► Amazon adapter ─┐
        ├──► Flipkart adapter├─ in parallel, 8s timeout each, failures isolated
        ├──► Croma adapter   │
        └──► Reliance adapter┘
        │
        ▼
  ProductMatcher (token similarity + storage/variant rules)
        │
        ▼
  save products (MongoDB / in-memory) ──► cache ──► sorted response
```

Every store implements one interface, so adding a store (or a real shopping API) means adding one class:

```csharp
public interface IPriceSource
{
    string StoreName { get; }
    Task<IReadOnlyList<Offer>> SearchAsync(string query, CancellationToken ct);
}
```

### How product matching works

1. **Normalize** each title: lowercase, join units (`128 GB` becomes `128gb`), drop filler words, generic words
   ("smartphone", "wireless") and colours.
2. **Compare** token sets with Jaccard similarity; at least 0.6 is a candidate match.
3. **Hard rules** that similarity alone gets wrong: different storage sizes, or a variant word
   (`Pro`, `Ultra`, `Max`, `Plus`, `FE`...) on only one side, mean **different products**.

## Project structure

The API is a Web API, so in MVC terms the **Models** are in `PriceWise.Domain`, the **Controllers** are in
`PriceWise.Api/Controllers`, and the **View** is the Angular frontend. Business logic sits in `PriceWise.Application`
so it can be tested without ASP.NET or a database.

```
backend/
├─ src/
│  ├─ PriceWise.Domain/          Product, Offer (no dependencies)
│  ├─ PriceWise.Application/     IPriceSource, ProductMatcher, SearchService
│  ├─ PriceWise.Infrastructure/  mock store adapters, MongoDB + in-memory repositories
│  └─ PriceWise.Api/             Controllers (Search, Products, Stores), CORS, rate limiting, OpenAPI
├─ tests/PriceWise.Tests/        xUnit tests
├─ Dockerfile
└─ global.json                   pins .NET 10 SDK, enables the new test runner
docker-compose.yml               API + MongoDB for local development
```

## API

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/search?q={text}&sort={Relevance\|PriceLowToHigh\|PriceHighToLow\|Rating}` | Search all stores |
| GET | `/api/products/{id}` | One product with every store's offer |
| GET | `/api/stores` | Stores being compared |
| GET | `/health` | Health check |
| GET | `/swagger` | Interactive API docs |

## Run locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
cd backend
dotnet run --project src/PriceWise.Api
```

Open http://localhost:5080/swagger and try a search such as `iphone 15`, `galaxy`, `apple` or `sony`.

Run the tests:

```bash
cd backend
dotnet test --solution PriceWise.slnx
```

With Docker (API + MongoDB):

```bash
docker compose up --build
```

Then open http://localhost:8080/swagger.

## Configuration

| Setting | Purpose | Default |
|---|---|---|
| `ConnectionStrings__Mongo` | MongoDB connection string; empty means in-memory | empty |
| `Mongo__Database` | MongoDB database name | `pricewise` |
| `Cors__AllowedOrigins__0` | Frontend origin allowed to call the API | `http://localhost:4200` |

## Demo data

Store results currently come from mock adapters with a small demo catalog (13 products, 4 stores), so the
project runs with no API keys and no cost. Prices are illustrative only, and "view at store" links go to each
store's search page. Real data sources plug in behind `IPriceSource`.

## Roadmap

- [x] Backend: search, matching, caching, MongoDB, tests, Docker
- [ ] Angular frontend (search, results, product comparison page)
- [ ] Deploy: API on Render, MongoDB Atlas, frontend on Netlify
- [ ] Price history in PostgreSQL + chart
- [ ] Price-drop email alerts
- [ ] A real shopping-data source
