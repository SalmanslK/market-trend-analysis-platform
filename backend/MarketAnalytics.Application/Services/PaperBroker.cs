using MarketAnalytics.Application.Interfaces.Services;

namespace MarketAnalytics.Application.Services;

/// <summary>Fills every order in full at the day's close. No real order is placed.</summary>
public class PaperBroker : ITradeBroker
{
    public BrokerFill? Execute(BrokerOrder order, decimal close, decimal feePercent) =>
        new(order.Shares, close, order.Shares * close * feePercent / 100);
}
