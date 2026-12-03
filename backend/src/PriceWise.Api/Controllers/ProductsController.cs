using Microsoft.AspNetCore.Mvc;
using PriceWise.Application.Search;
using PriceWise.Domain;

namespace PriceWise.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(SearchService search) : ControllerBase
{
    [HttpGet("{id}")]
    [EndpointSummary("Get one product (from a previous search) with all its store offers")]
    [ProducesResponseType<Product>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Product>> GetById(string id, CancellationToken ct)
    {
        var product = await search.GetProductAsync(id, ct);
        return product is null ? NotFound() : product;
    }
}
