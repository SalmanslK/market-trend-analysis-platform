using System.Text.Json;
using MarketAnalytics.Application.Services;
using MarketAnalytics.Infrastructure.Economy;

namespace MarketAnalytics.Tests;

public class EconomyTests
{
    private static readonly string[] Rates =
    {
        "# State Bank policy rate",
        "2026-04-28,11.5",
        "2025-12-16,10.5",
        "2026-10-27,12",
        "not a line",
    };

    [Fact]
    public void PolicyRate_IsTheNewestThatHasTakenEffect()
    {
        var rate = EconomyData.LatestPolicyRate(Rates, new DateTime(2026, 11, 16))!;

        Assert.Equal(12m, rate.Percent);
        Assert.Equal(new DateTime(2026, 10, 27), rate.Since.Date);
        Assert.Equal(11.5m, rate.Previous);
    }

    [Fact]
    public void PolicyRate_IgnoresADecisionNotYetInEffect()
    {
        var rate = EconomyData.LatestPolicyRate(Rates, new DateTime(2026, 10, 26))!;

        Assert.Equal(11.5m, rate.Percent);
    }

    [Fact]
    public void MonthlyInflation_IsTheNewestMonth()
    {
        var inflation = EconomyData.LatestMonthlyInflation(new[] { "# PBS", "2026-10,9.61", "2026-09,10.26" })!;

        Assert.Equal(9.61m, inflation.Percent);
        Assert.Equal(new DateTime(2026, 10, 1), inflation.Month.Date);
    }

    [Fact]
    public void AnnualInflation_ReadsTheSavedCopyAndTheWorldBankAlike()
    {
        var saved = EconomyData.AnnualInflation(new[] { "# World Bank", "2024,12.63", "2025,3.55" });
        using var doc = JsonDocument.Parse("""[{"page":1},[{"date":"2025","value":3.5455},{"date":"2024","value":12.6342},{"date":"2026","value":null}]]""");
        var live = EconomyProvider.ParseWorldBank(doc);

        Assert.Equal(new[] { 2024, 2025 }, saved.Select(r => r.Year));
        Assert.Equal(new[] { 2024, 2025 }, live.Select(r => r.Year));
        Assert.Equal(saved.Select(r => r.Percent), live.Select(r => r.Percent));
    }

    [Fact]
    public void WorldBank_AnErrorAnswerGivesNoRows()
    {
        using var doc = JsonDocument.Parse("""[{"message":[{"id":"120","value":"Invalid value"}]}]""");

        Assert.Empty(EconomyProvider.ParseWorldBank(doc));
    }
}
