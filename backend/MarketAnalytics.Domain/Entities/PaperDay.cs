namespace MarketAnalytics.Domain.Entities;

/// <summary>The paper account's value at one trading day's close, and the KMI-30's for comparison. Never changed once saved.</summary>
public class PaperDay
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public DateTime Date { get; set; }
    public decimal Value { get; set; }
    public decimal BenchmarkValue { get; set; }
}
