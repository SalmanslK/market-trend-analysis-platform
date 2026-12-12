using MarketAnalytics.Application.DTOs;

namespace MarketAnalytics.Application.Interfaces.Services;

/// <summary>Pakistan's policy rate and inflation (see EconomyData for the files they come from).</summary>
public interface IEconomyProvider
{
    Task<EconomyDto> GetAsync(CancellationToken cancellationToken = default);
}
