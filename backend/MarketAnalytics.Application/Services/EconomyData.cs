using System.Globalization;
using MarketAnalytics.Application.DTOs;

namespace MarketAnalytics.Application.Services;

/// <summary>
/// Reads the small data files behind the economy figures (scripts/research/data, shared with the research): the State
/// Bank policy rate ("yyyy-MM-dd,rate"), monthly inflation ("yyyy-MM,percent") and yearly inflation ("yyyy,percent").
/// Lines starting with # are notes. Badly formed lines are skipped rather than failing the page.
/// </summary>
public static class EconomyData
{
    public static PolicyRateDto? LatestPolicyRate(IEnumerable<string> lines, DateTime today)
    {
        var rates = Rows(lines)
            .Select(r => (Ok: DateTime.TryParseExact(r.Key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d), Date: d, r.Value))
            .Where(r => r.Ok && r.Date <= today)
            .OrderBy(r => r.Date)
            .ToList();
        if (rates.Count == 0)
            return null;
        return new PolicyRateDto
        {
            Percent = rates[^1].Value,
            Since = DateTime.SpecifyKind(rates[^1].Date, DateTimeKind.Utc),
            Previous = rates.Count > 1 ? rates[^2].Value : null,
        };
    }

    public static MonthlyInflationDto? LatestMonthlyInflation(IEnumerable<string> lines) => Rows(lines)
        .Select(r => (Ok: DateTime.TryParseExact(r.Key, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d), Date: d, r.Value))
        .Where(r => r.Ok)
        .OrderBy(r => r.Date)
        .Select(r => new MonthlyInflationDto { Month = DateTime.SpecifyKind(r.Date, DateTimeKind.Utc), Percent = r.Value })
        .LastOrDefault();

    public static List<AnnualInflationDto> AnnualInflation(IEnumerable<string> lines) => Rows(lines)
        .Where(r => r.Key.Length == 4 && int.TryParse(r.Key, out _))
        .Select(r => new AnnualInflationDto { Year = int.Parse(r.Key, CultureInfo.InvariantCulture), Percent = r.Value })
        .GroupBy(r => r.Year)
        .Select(g => g.Last())
        .OrderBy(r => r.Year)
        .ToList();

    private static IEnumerable<(string Key, decimal Value)> Rows(IEnumerable<string> lines)
    {
        foreach (var line in lines)
        {
            var text = line.Trim();
            if (text.Length == 0 || text.StartsWith('#'))
                continue;
            var parts = text.Split(',');
            if (parts.Length >= 2 && decimal.TryParse(parts[1].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
                yield return (parts[0].Trim(), value);
        }
    }
}
