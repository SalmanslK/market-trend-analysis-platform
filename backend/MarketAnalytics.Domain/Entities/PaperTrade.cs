namespace MarketAnalytics.Domain.Entities;

/// <summary>A pretend purchase or sale that happened, or a split. Never changed once saved.</summary>
public class PaperTrade
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public int InstrumentId { get; set; }
    public DateTime Date { get; set; }

    /// <summary>One of <see cref="PaperSide"/>.</summary>
    public string Side { get; set; } = string.Empty;

    /// <summary>One of <see cref="PaperReason"/>.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Shares bought or sold; for a split, the shares held after it.</summary>
    public int Shares { get; set; }

    public decimal Price { get; set; }
    public decimal Fee { get; set; }

    /// <summary>For a sale, the gain or loss after both fees.</summary>
    public decimal? Profit { get; set; }

    public Instrument Instrument { get; set; } = null!;
}
