namespace MarketAnalytics.Domain.Entities;

/// <summary>Shares the paper account owns now.</summary>
public class PaperHolding
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public int InstrumentId { get; set; }

    public int Shares { get; set; }

    /// <summary>The buying price per share, without the fee.</summary>
    public decimal Cost { get; set; }

    /// <summary>The fee paid on the shares still held.</summary>
    public decimal BuyFee { get; set; }

    public DateTime BoughtOn { get; set; }

    /// <summary>The last day the share had a price, and that price. A later change to it means a split.</summary>
    public DateTime LastDate { get; set; }
    public decimal LastPrice { get; set; }

    public Instrument Instrument { get; set; } = null!;
}
