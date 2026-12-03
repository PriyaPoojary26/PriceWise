using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PriceWise.Application.Search;

namespace PriceWise.Api.Controllers;

[ApiController]
[Route("api/search")]
public sealed class SearchController(SearchService search) : ControllerBase
{
    public const string RateLimitPolicy = "search";

    [HttpGet]
    [EnableRateLimiting(RateLimitPolicy)]
    [EndpointSummary("Search every store and group matching offers into products")]
    [ProducesResponseType<SearchResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SearchResult>> Search(
        [FromQuery] string? q,
        [FromQuery] SortOption sort = SortOption.Relevance,
        CancellationToken ct = default)
    {
        var query = q?.Trim() ?? "";
        if (query.Length is < 2 or > 100)
        {
            ModelState.AddModelError("q", "Search text must be between 2 and 100 characters.");
            return ValidationProblem(ModelState);
        }

        return await search.SearchAsync(query, sort, ct);
    }
}
