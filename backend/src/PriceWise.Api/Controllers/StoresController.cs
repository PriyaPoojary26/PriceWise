using Microsoft.AspNetCore.Mvc;
using PriceWise.Application.Search;

namespace PriceWise.Api.Controllers;

[ApiController]
[Route("api/stores")]
public sealed class StoresController(SearchService search) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List the price sources PriceWise uses (live when configured, otherwise demo stores)")]
    public IEnumerable<string> GetAll() => search.StoreNames;
}
