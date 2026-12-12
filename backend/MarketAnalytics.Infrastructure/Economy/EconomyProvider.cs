using System.Globalization;
using System.Text.Json;
using MarketAnalytics.Application.DTOs;
using MarketAnalytics.Application.Interfaces.Services;
using MarketAnalytics.Application.Services;
using Microsoft.Extensions.Logging;

namespace MarketAnalytics.Infrastructure.Economy;

/// <summary>
/// The policy rate and monthly inflation come from files kept in the repository (copied next to the API); yearly
/// inflation comes from the World Bank's free API, kept for a day, with a saved copy for when the site is down.
/// </summary>
public class EconomyProvider : IEconomyProvider
{
    public const string WorldBankUrl = "https://api.worldbank.org/v2/country/PAK/indicator/FP.CPI.TOTL.ZG?format=json&per_page=100";
    public static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "economy");

    private static readonly SemaphoreSlim Gate = new(1, 1);
    // Last answer from the World Bank, or the time of the last failure (with no rows) so a down site isn't asked again
    // on every request
    private static (DateTime At, List<AnnualInflationDto>? Rows)? _worldBank;

    private readonly HttpClient _http;
    private readonly ILogger<EconomyProvider> _logger;

    public EconomyProvider(HttpClient http, ILogger<EconomyProvider> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<EconomyDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var live = await WorldBankAsync(cancellationToken);
        return new EconomyDto
        {
            PolicyRate = EconomyData.LatestPolicyRate(Read("sbp-policy-rate.csv"), DateTime.UtcNow.Date),
            Inflation = EconomyData.LatestMonthlyInflation(Read("pakistan-inflation.csv")),
            AnnualInflation = live ?? EconomyData.AnnualInflation(Read("pakistan-inflation-annual.csv")),
            AnnualSource = live != null ? "World Bank" : "World Bank (saved copy)",
        };
    }

    private async Task<List<AnnualInflationDto>?> WorldBankAsync(CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            if (_worldBank is { } cached && cached.At > DateTime.UtcNow.AddHours(cached.Rows == null ? -1 : -24))
                return cached.Rows;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            await using var stream = await _http.GetStreamAsync(WorldBankUrl, timeout.Token);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: timeout.Token);
            var rows = ParseWorldBank(doc);
            _worldBank = (DateTime.UtcNow, rows.Count > 0 ? rows : null);
            return _worldBank.Value.Rows;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning("World Bank inflation unavailable ({Message}); using the saved copy", ex.Message);
            _worldBank = (DateTime.UtcNow, null);
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>The World Bank answer is [paging, [{"date": "2025", "value": 3.5}, ...]], newest first.</summary>
    public static List<AnnualInflationDto> ParseWorldBank(JsonDocument doc)
    {
        var rows = new List<AnnualInflationDto>();
        if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() < 2
            || doc.RootElement[1].ValueKind != JsonValueKind.Array)
            return rows;
        foreach (var item in doc.RootElement[1].EnumerateArray())
        {
            if (item.TryGetProperty("date", out var date) && int.TryParse(date.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var year)
                && item.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Number)
                rows.Add(new AnnualInflationDto { Year = year, Percent = Math.Round(value.GetDecimal(), 2) });
        }
        return rows.OrderBy(r => r.Year).ToList();
    }

    private IEnumerable<string> Read(string file)
    {
        var path = Path.Combine(Folder, file);
        if (File.Exists(path))
            return File.ReadAllLines(path);
        _logger.LogWarning("Economy data file missing: {Path}", path);
        return [];
    }
}
