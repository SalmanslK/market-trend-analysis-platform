using Microsoft.AspNetCore.Mvc;
using MarketAnalytics.Application.DTOs;
using MarketAnalytics.Application.Services;
using MarketAnalytics.Infrastructure.Updates;

namespace MarketAnalytics.Api.Controllers;

/// <summary>
/// The paper account: pretend money following the steady signal, against holding the KMI-30.
/// </summary>
[ApiController]
[Route("api/paper-trading")]
public class PaperTradingController : ControllerBase
{
    private readonly PaperTrader _paperTrader;

    public PaperTradingController(PaperTrader paperTrader)
    {
        _paperTrader = paperTrader;
    }

    [HttpGet]
    public async Task<ActionResult<PaperTradingDto>> Get(CancellationToken cancellationToken) =>
        Ok(await _paperTrader.GetAsync(cancellationToken));

    /// <summary>Changes the cost of later trades, in percent.</summary>
    [HttpPut("fee")]
    public async Task<ActionResult> SetFee(PaperFeeDto fee, CancellationToken cancellationToken)
    {
        if (fee.FeePercent is < 0 or > PaperTradingEngine.MaxFeePercent)
            return BadRequest($"The cost of a trade must be from 0 to {PaperTradingEngine.MaxFeePercent}%.");
        return await _paperTrader.SetFeeAsync(fee.FeePercent, cancellationToken)
            ? NoContent()
            : NotFound("The paper account has not started yet.");
    }
}
