namespace MarketAnalytics.Application.DTOs;

/// <summary>The paper account as of its last trading day. Money is in rupees, changes and falls in percent.</summary>
public class PaperTradingDto
{
    /// <summary>False until the first price update after this feature was installed.</summary>
    public bool Started { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? LastDate { get; set; }
    public decimal StartCash { get; set; }
    public decimal FeePercent { get; set; }
    public decimal MaxFeePercent { get; set; }
    public decimal Value { get; set; }
    public decimal Cash { get; set; }
    public decimal Unsettled { get; set; }
    public decimal Change { get; set; }
    public decimal BenchmarkValue { get; set; }
    public decimal BenchmarkChange { get; set; }

    /// <summary>The largest fall from an earlier high, zero or negative.</summary>
    public decimal WorstFall { get; set; }
    public decimal BenchmarkWorstFall { get; set; }
    public decimal FeesPaid { get; set; }
    public int CompletedSales { get; set; }
    public int ProfitableSales { get; set; }
    public List<string> Symbols { get; set; } = new();
    public List<PaperHoldingDto> Holdings { get; set; } = new();
    public List<PaperOrderDto> Orders { get; set; } = new();
    /// <summary>Newest first.</summary>
    public List<PaperTradeDto> Trades { get; set; } = new();
    public List<PaperDayDto> Days { get; set; } = new();
}

public class PaperHoldingDto
{
    public string Symbol { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Shares { get; set; }
    public decimal Cost { get; set; }
    public DateTime BoughtOn { get; set; }
    public decimal Price { get; set; }
    /// <summary>Older than the account's last date when the share has not traded since.</summary>
    public DateTime PriceDate { get; set; }
    public decimal Value { get; set; }
    /// <summary>Gain or loss since buying, after the buying fee.</summary>
    public decimal Profit { get; set; }
    public decimal ProfitPercent { get; set; }
}

public class PaperOrderDto
{
    public string Symbol { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime DecidedOn { get; set; }
}

public class PaperTradeDto
{
    public DateTime Date { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public int Shares { get; set; }
    public decimal Price { get; set; }
    public decimal Fee { get; set; }
    public decimal? Profit { get; set; }
}

public class PaperDayDto
{
    public DateTime Date { get; set; }
    public decimal Value { get; set; }
    public decimal BenchmarkValue { get; set; }
}

public class PaperFeeDto
{
    public decimal FeePercent { get; set; }
}
