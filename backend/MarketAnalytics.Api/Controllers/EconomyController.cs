using MarketAnalytics.Application.DTOs;
using MarketAnalytics.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace MarketAnalytics.Api.Controllers;

/// <summary>Pakistan's policy rate and inflation, for real (after-inflation) returns.</summary>
[ApiController]
[Route("api/[controller]")]
public class EconomyController : ControllerBase
{
    private readonly IEconomyProvider _economy;

    public EconomyController(IEconomyProvider economy)
    {
        _economy = economy;
    }

    [HttpGet]
    public async Task<ActionResult<EconomyDto>> Get(CancellationToken cancellationToken) =>
        Ok(await _economy.GetAsync(cancellationToken));
}
