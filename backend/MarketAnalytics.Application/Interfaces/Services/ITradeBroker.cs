namespace MarketAnalytics.Application.Interfaces.Services;

public record BrokerOrder(int InstrumentId, string Side, int Shares);

/// <summary>What was really traded; the fee is in rupees.</summary>
public record BrokerFill(int Shares, decimal Price, decimal Fee);

/// <summary>
/// Carries out orders. Only a pretend broker exists; a real one would implement this and return what it really bought
/// or sold, which may be less than was asked for.
/// </summary>
public interface ITradeBroker
{
    /// <summary>Returns null when nothing was traded.</summary>
    BrokerFill? Execute(BrokerOrder order, decimal close, decimal feePercent);
}
