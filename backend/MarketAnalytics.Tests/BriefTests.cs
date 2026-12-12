using MarketAnalytics.Application.Services;
using MarketAnalytics.Domain.ValueObjects;
using MarketAnalytics.Infrastructure.Brief;

namespace MarketAnalytics.Tests;

public class BriefTests
{
    private static List<PriceDataPoint> Prices(Func<int, double> price, int days) =>
        Enumerable.Range(0, days)
            .Select(i => new PriceDataPoint(new DateTime(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(i), (decimal)price(i)))
            .ToList();

    [Fact]
    public void Outlook_InASteadyRise_EveryPastUpDayEndedHigher()
    {
        // Rising 0.1% a day: the trend is Up throughout, and every later price is higher
        var prices = Prices(i => 100 * Math.Pow(1.001, i), 900);

        var outlook = HistoricalOutlook.Compute("TEST", prices, new IndicatorCalculationService())!;

        Assert.Equal("Up", outlook.State);
        Assert.Equal(1, outlook.Spells);
        var month = outlook.Horizons[0];
        Assert.Equal("1 month", month.Label);
        Assert.Equal(100, month.SameState.ShareHigherPercent);
        // A calendar month ahead: 28 to 31 days of 0.1% a day (the series has a price every day, like a fund)
        Assert.InRange(month.SameState.MedianPercent, Math.Round((decimal)((Math.Pow(1.001, 28) - 1) * 100), 1), Math.Round((decimal)((Math.Pow(1.001, 31) - 1) * 100), 1));
        // Every day with a trend counts in "all days" too, here the same days
        Assert.Equal(month.AllDays.Days, month.SameState.Days);
    }

    [Fact]
    public void Outlook_YearIsACalendarYear_WhetherOrNotWeekendsHavePrices()
    {
        // The same steady rise priced every day (funds, gold) and on weekdays only (indices): "1 year" must span a
        // calendar year in both, not 252 rows (about 8 months of a series with weekend rows)
        var everyDay = Prices(i => 100 * Math.Pow(1.0005, i), 1200);
        var weekdays = everyDay.Where(p => p.DateTime.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)).ToList();

        var a = HistoricalOutlook.Compute("A", everyDay, new IndicatorCalculationService())!.Horizons[2];
        var b = HistoricalOutlook.Compute("B", weekdays, new IndicatorCalculationService())!.Horizons[2];

        var yearRise = Math.Round((decimal)((Math.Pow(1.0005, 365) - 1) * 100), 1);
        Assert.Equal("1 year", a.Label);
        Assert.Equal(12, a.Months);
        Assert.InRange(a.AllDays.MedianPercent, yearRise - 0.2m, yearRise + 0.2m);
        Assert.InRange(b.AllDays.MedianPercent, yearRise - 0.2m, yearRise + 0.4m);
    }

    [Fact]
    public void Outlook_NeedsTwoHundredDaysAndAMonthAfter()
    {
        Assert.Null(HistoricalOutlook.Compute("TEST", Prices(i => 100 + i, 210), new IndicatorCalculationService()));
    }

    [Fact]
    public void SplitSources_MovesTheSourcesSectionIntoAList()
    {
        var brief = "## Today in one paragraph\nCalm.\n\n## Sources\n- Reuters: Oil steadies - https://example.com/oil\n- https://example.org/imf\n- Reuters again - https://example.com/oil\n";

        var (text, sources) = ClaudeCodeBriefWriter.SplitSources(brief);

        Assert.Equal("## Today in one paragraph\nCalm.", text);
        Assert.Equal(2, sources.Count);
        Assert.Equal("Reuters: Oil steadies", sources[0].Title);
        Assert.Equal("https://example.com/oil", sources[0].Url);
        Assert.Equal("https://example.org/imf", sources[1].Title);
    }

    [Fact]
    public void SplitSources_LeavesABriefWithoutSourcesAlone()
    {
        var (text, sources) = ClaudeCodeBriefWriter.SplitSources("## Gold\nUp.\n");
        Assert.Equal("## Gold\nUp.", text);
        Assert.Empty(sources);
    }

    [Theory]
    [InlineData("""{"type":"result","is_error":false,"result":"## Gold\nUp."}""", "## Gold\nUp.", false)]
    [InlineData("""{"type":"result","is_error":true,"result":"Usage limit reached"}""", "Usage limit reached", true)]
    [InlineData("not json", null, true)]
    public void ParseResult_ReadsClaudeCodeJson(string output, string? text, bool isError)
    {
        Assert.Equal((text, isError), ClaudeCodeBriefWriter.ParseResult(output));
    }
}

public class CloudBriefTests
{
    [Fact]
    public void CloudInstructions_MatchTheApps()
    {
        // The pakistan-market-brief skill (used by the cloud routine and in Claude) must write by the same rules as the app
        var skill = Path.Combine(".claude", "skills", "pakistan-market-brief");
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, skill)))
            dir = dir.Parent;
        Assert.NotNull(dir);

        var file = File.ReadAllText(Path.Combine(dir!.FullName, skill, "references", "writing-rules.md"));
        static string Normalize(string s) => string.Join("\n", s.Replace("\r", "").Split('\n').Select(l => l.TrimEnd())).Trim();
        Assert.Equal(Normalize(ClaudeCodeBriefWriter.SystemPrompt), Normalize(file));
    }
}
