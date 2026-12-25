namespace MarketAnalytics.Domain.Entities;

/// <summary>What one day's close decided, waiting to be carried out at the next close.</summary>
public class PaperOrder
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public int InstrumentId { get; set; }

    /// <summary><see cref="PaperSide.Buy"/> or <see cref="PaperSide.Sell"/>.</summary>
    public string Side { get; set; } = string.Empty;

    /// <summary>One of <see cref="PaperReason"/>.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>For a purchase, the most it may cost, fee included.</summary>
    public decimal Budget { get; set; }

    /// <summary>The order in which purchases use the cash, strongest signal first.</summary>
    public int Rank { get; set; }

    public DateTime DecidedOn { get; set; }

    public Instrument Instrument { get; set; } = null!;
}

public static class PaperSide
{
    public const string Buy = "Buy";
    public const string Sell = "Sell";
    /// <summary>Not a trade: a split or bonus issue changed the number of shares.</summary>
    public const string Split = "Split";
}

public static class PaperReason
{
    public const string SignalBuy = "SignalBuy";
    public const string SignalSell = "SignalSell";
    public const string StopLoss = "StopLoss";
    public const string Split = "Split";
}
