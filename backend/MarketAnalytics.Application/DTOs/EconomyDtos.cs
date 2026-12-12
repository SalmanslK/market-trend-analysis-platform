namespace MarketAnalytics.Application.DTOs;

/// <summary>Pakistan's interest rate and inflation: what cash earns against how fast prices rise.</summary>
public class EconomyDto
{
    public PolicyRateDto? PolicyRate { get; set; }
    /// <summary>The newest monthly inflation figure (change in consumer prices over the 12 months to that month).</summary>
    public MonthlyInflationDto? Inflation { get; set; }
    /// <summary>Inflation for each calendar year, oldest first.</summary>
    public List<AnnualInflationDto> AnnualInflation { get; set; } = new();
    /// <summary>Where the yearly figures came from: "World Bank" (live) or "World Bank (saved copy)".</summary>
    public string AnnualSource { get; set; } = string.Empty;
}

public class PolicyRateDto
{
    public decimal Percent { get; set; }
    /// <summary>When this rate took effect.</summary>
    public DateTime Since { get; set; }
    /// <summary>The rate before this one; null for the first.</summary>
    public decimal? Previous { get; set; }
}

public class MonthlyInflationDto
{
    public decimal Percent { get; set; }
    /// <summary>The first day of the month the figure is for.</summary>
    public DateTime Month { get; set; }
}

public class AnnualInflationDto
{
    public int Year { get; set; }
    public decimal Percent { get; set; }
}
