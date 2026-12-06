# PriceWise

**Search once, compare prices across online stores.**

When you want to buy something online, the first question is *"where is it cheapest?"*, and answering it means
searching Amazon, Flipkart, Croma and others one by one. PriceWise searches them all at once, recognises the
same product across stores even when each store words it differently, and highlights the best deal.

> Status: backend and Angular frontend complete, with live prices. Deployed on Render, MongoDB Atlas and Netlify.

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
| Frontend | Angular 22 (standalone components, signals, lazy-loaded routes), SCSS, Vitest |
| API | ASP.NET Core Web API with controllers, .NET 10 |
| Architecture | Clean architecture (Domain, Application, Infrastructure, Api) with MVC-style controllers in the Api layer |
| Database | MongoDB (optional; in-memory store when not configured) |
| Cache | `IDistributedCache` (in-memory now, Redis-ready) |
| Tests | xUnit v3 |
| DevOps | Docker (multi-stage), docker-compose, Git |
| Hosting ($0) | API on Render, MongoDB Atlas M0, frontend on Netlify |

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
frontend/src/app/
├─ core/                         API models and PriceApi (the only code that calls the API)
├─ pages/                        home, search results, product comparison, not found (lazy-loaded)
└─ shared/                       search box, product card, ₹ formatting pipe
docker-compose.yml               API + MongoDB for local development
```

The frontend keeps the search in the URL (`/search?q=iphone&sort=PriceLowToHigh`), so results can be bookmarked
and shared, and the back button works as expected.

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

Then, in a second terminal, start the frontend (requires Node 20.19+, 22.12+ or 24):

```bash
cd frontend
npm install
npm start
```

Open http://localhost:4200.

Run the tests:

```bash
cd backend
dotnet test --solution PriceWise.slnx

cd ../frontend
npm test -- --watch=false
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
| `SerpApi__ApiKey` | SerpApi key for live Google Shopping prices; empty means demo data | empty |
| `SerpApi__DailyLimit` | Most live searches per day | `8` |
| `Search__CacheHours` | How long search results are reused | `6` |

## Live prices and demo data

**Live:** with a [SerpApi](https://serpapi.com) key, searches use **Google results for India**. One call returns
the product pages of many stores (Flipkart, Amazon, Vijay Sales, Croma and more) with the price, rating and stock
Google shows for each, and a direct link to the store. Google Shopping is used only as a backup when the web search
finds no priced listing, because it often returns unrelated "suggested" products. Listings that don't contain every
word of the search are filtered out. The free plan (about 250 searches a month) is protected by:

- a **6-hour cache**, so repeated searches cost nothing
- a **daily limit** (default 8 live searches a day), so a burst of traffic can't use up the month
- the existing per-user **rate limit**

**Demo:** with no key, or when the daily limit is reached or the API is down, the app falls back to mock adapters
with a small demo catalog (13 products, 4 stores) and shows a "demo data" banner. The site never breaks and never
costs money.

Set the key locally with user-secrets (stored outside the repo):

```bash
cd backend
dotnet user-secrets set "SerpApi:ApiKey" "<your key>" --project src/PriceWise.Api
```

In production, set the `SerpApi__ApiKey` environment variable on the host. Never commit the key.

## Deployment ($0)

| Part | Host | Config in this repo |
|---|---|---|
| API (Docker) | Render free web service, Singapore | [`render.yaml`](render.yaml), [`backend/Dockerfile`](backend/Dockerfile) |
| Database | MongoDB Atlas M0 (free forever) | connection string as a Render secret |
| Frontend | Netlify free | [`netlify.toml`](netlify.toml) |

1. **MongoDB Atlas:** create a free M0 cluster and a database user, and allow access from anywhere (`0.0.0.0/0`;
   Render's free plan has no fixed IP address). Copy the `mongodb+srv://…` connection string.
2. **Render:** New > Blueprint > this repository. Render reads `render.yaml` and asks for the secrets:
   `SerpApi__ApiKey`, `ConnectionStrings__Mongo`, and `Cors__AllowedOrigins__0` (the Netlify address; it can be
   filled in after step 3).
3. **Netlify:** Add new site > Import from Git > this repository. `netlify.toml` sets everything. The production
   build calls the API at the address in `frontend/src/environments/environment.ts`.

Every push to `main` redeploys both. The browser calls the Render API directly rather than through a Netlify
proxy, because Netlify's proxy gives up after about 26 seconds and the free Render server sleeps after 15 minutes
without traffic and can take up to a minute to wake. The site shows a "waking up" note while that happens.

## Roadmap

- [x] Backend: search, matching, caching, MongoDB, tests, Docker
- [x] Angular frontend (search, results, product comparison page)
- [x] Deploy: API on Render, MongoDB Atlas, frontend on Netlify
- [ ] Price history in PostgreSQL + chart
- [ ] Price-drop email alerts
- [ ] A real shopping-data source
