using Microsoft.AspNetCore.Mvc;
using PriceWise.Application.Abstractions;

namespace PriceWise.Api.Controllers;

[ApiController]
[Route("api/stores")]
public sealed class StoresController(IEnumerable<IPriceSource> sources) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List the stores PriceWise compares")]
    public IEnumerable<string> GetAll() => sources.Select(s => s.StoreName);
}
