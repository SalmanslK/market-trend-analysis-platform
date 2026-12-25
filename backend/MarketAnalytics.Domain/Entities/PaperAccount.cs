namespace MarketAnalytics.Domain.Entities;

/// <summary>
/// A pretend account that follows the steady signal (docs/plans/paper-trading.md). It holds the state after the last
/// trading day worked out; what happened on each day is in <see cref="Trades"/> and <see cref="Days"/>, which are only
/// ever added to.
/// </summary>
public class PaperAccount
{
    /// <summary>There is one account; a fixed id stops two writers from opening two.</summary>
    public const int TheId = 1;

    public int Id { get; set; } = TheId;

    public decimal StartCash { get; set; }

    /// <summary>The cost of every purchase and sale, in percent.</summary>
    public decimal FeePercent { get; set; }

    public decimal Cash { get; set; }

    /// <summary>From the last trading day's sales: worth something, but not yet spendable (T+1 settlement).</summary>
    public decimal Unsettled { get; set; }

    /// <summary>The first and the last trading day worked out: UTC dates with no time part.</summary>
    public DateTime StartDate { get; set; }
    public DateTime? LastDate { get; set; }

    /// <summary>What the same money would be worth held in the KMI-30, and the index's close at <see cref="LastDate"/>.</summary>
    public decimal BenchmarkValue { get; set; }
    public decimal BenchmarkPrice { get; set; }

    /// <summary>False on the first day only: like the account, the comparison buys at the next close.</summary>
    public bool BenchmarkBought { get; set; }

    public List<PaperHolding> Holdings { get; set; } = new();
    public List<PaperOrder> Orders { get; set; } = new();
    public List<PaperTrade> Trades { get; set; } = new();
    public List<PaperDay> Days { get; set; } = new();

    public decimal Value => Cash + Unsettled + Holdings.Sum(h => h.Shares * h.LastPrice);
}
