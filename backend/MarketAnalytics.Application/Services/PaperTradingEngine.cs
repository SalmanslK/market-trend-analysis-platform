using MarketAnalytics.Application.Interfaces.Services;
using MarketAnalytics.Domain.Entities;

namespace MarketAnalytics.Application.Services;

/// <summary>
/// A share's steady score at a day's close, and the first day of the unbroken run of Buy readings it belongs to
/// (null when it doesn't say Buy).
/// </summary>
public record PaperSignal(double Score, DateTime? BuySince);

/// <summary>
/// The paper account's rules for one trading day (docs/plans/paper-trading.md, section 3). Decisions use that day's
/// close and are carried out at the next one, so nothing is bought at a price that helped decide it.
/// </summary>
public class PaperTradingEngine
{
    public const decimal StartCash = 1_000_000m;
    public const decimal DefaultFeePercent = BacktestService.DefaultCostPercent;
    public const decimal MaxFeePercent = 5m;
    /// <summary>Of the account's value when the purchase is decided.</summary>
    public const decimal MaxPositionShare = 0.10m;
    public const decimal StopLoss = 0.10m;

    private readonly ITradeBroker _broker;

    public PaperTradingEngine(ITradeBroker broker)
    {
        _broker = broker;
    }

    public static PaperAccount Open(DateTime day) => new()
    {
        StartCash = StartCash,
        Cash = StartCash,
        FeePercent = DefaultFeePercent,
        BenchmarkValue = StartCash,
        StartDate = day,
    };

    /// <summary>
    /// Works out one trading day. <paramref name="closes"/> leaves out shares with no usable price that day.
    /// </summary>
    public void Step(
        PaperAccount account,
        DateTime day,
        IReadOnlyDictionary<int, decimal> closes,
        IReadOnlyDictionary<int, PaperSignal> signals,
        decimal benchmarkClose)
    {
        if (account.LastDate >= day)
            throw new InvalidOperationException($"{day:yyyy-MM-dd} is already in the paper account's record");

        account.Cash += account.Unsettled;
        account.Unsettled = 0;
        Trade(account, day, closes);

        foreach (var holding in account.Holdings)
        {
            if (closes.TryGetValue(holding.InstrumentId, out var close))
                (holding.LastDate, holding.LastPrice) = (day, close);
        }

        HoldBenchmark(account, benchmarkClose);
        account.LastDate = day;
        account.Days.Add(new PaperDay { Date = day, Value = account.Value, BenchmarkValue = account.BenchmarkValue });
        Decide(account, day, closes, signals);
    }

    private void Trade(PaperAccount account, DateTime day, IReadOnlyDictionary<int, decimal> closes)
    {
        foreach (var order in account.Orders.OrderBy(o => o.Side == PaperSide.Sell ? 0 : 1).ThenBy(o => o.Rank).ToList())
        {
            var hasPrice = closes.TryGetValue(order.InstrumentId, out var close);
            if (order.Side == PaperSide.Sell)
            {
                // A sale stays wanted until all of it is done; a purchase is for the next day only
                if (!hasPrice || !Sell(account, day, order, close))
                    continue;
            }
            else if (hasPrice)
            {
                Buy(account, day, order, close);
            }
            account.Orders.Remove(order);
        }
    }

    private void Buy(PaperAccount account, DateTime day, PaperOrder order, decimal close)
    {
        var shares = (int)(Math.Min(order.Budget, account.Cash) / (close * (1 + account.FeePercent / 100)));
        if (shares < 1)
            return;
        var fill = _broker.Execute(new BrokerOrder(order.InstrumentId, PaperSide.Buy, shares), close, account.FeePercent);
        if (fill is null || fill.Shares < 1)
            return;

        account.Cash -= fill.Shares * fill.Price + fill.Fee;
        account.Holdings.Add(new PaperHolding
        {
            InstrumentId = order.InstrumentId,
            Shares = fill.Shares,
            Cost = fill.Price,
            BuyFee = fill.Fee,
            BoughtOn = day,
            LastDate = day,
            LastPrice = close,
        });
        Record(account, day, order, fill, profit: null);
    }

    /// <summary>Returns true when the whole holding is sold.</summary>
    private bool Sell(PaperAccount account, DateTime day, PaperOrder order, decimal close)
    {
        var holding = account.Holdings.Single(h => h.InstrumentId == order.InstrumentId);
        var fill = _broker.Execute(new BrokerOrder(order.InstrumentId, PaperSide.Sell, holding.Shares), close, account.FeePercent);
        if (fill is null || fill.Shares < 1)
            return false;

        var received = fill.Shares * fill.Price - fill.Fee;
        var buyFee = holding.BuyFee * fill.Shares / holding.Shares;
        account.Unsettled += received;
        Record(account, day, order, fill, profit: received - fill.Shares * holding.Cost - buyFee);

        holding.Shares -= fill.Shares;
        holding.BuyFee -= buyFee;
        if (holding.Shares > 0)
            return false;
        account.Holdings.Remove(holding);
        return true;
    }

    private static void Record(PaperAccount account, DateTime day, PaperOrder order, BrokerFill fill, decimal? profit) =>
        account.Trades.Add(new PaperTrade
        {
            InstrumentId = order.InstrumentId,
            Date = day,
            Side = order.Side,
            Reason = order.Reason,
            Shares = fill.Shares,
            Price = fill.Price,
            Fee = fill.Fee,
            Profit = profit,
        });

    private static void HoldBenchmark(PaperAccount account, decimal close)
    {
        if (account.LastDate is not null)
        {
            if (account.BenchmarkBought)
                account.BenchmarkValue *= close / account.BenchmarkPrice;
            else
                (account.BenchmarkValue, account.BenchmarkBought) = (account.BenchmarkValue * (1 - account.FeePercent / 100), true);
        }
        account.BenchmarkPrice = close;
    }

    private static void Decide(
        PaperAccount account, DateTime day, IReadOnlyDictionary<int, decimal> closes, IReadOnlyDictionary<int, PaperSignal> signals)
    {
        void Add(int instrumentId, string side, string reason, decimal budget = 0, int rank = 0) =>
            account.Orders.Add(new PaperOrder
            {
                InstrumentId = instrumentId, Side = side, Reason = reason, Budget = budget, Rank = rank, DecidedOn = day,
            });

        foreach (var holding in account.Holdings)
        {
            if (account.Orders.Any(o => o.InstrumentId == holding.InstrumentId) || !closes.TryGetValue(holding.InstrumentId, out var close))
                continue;
            if (close <= holding.Cost * (1 - StopLoss))
                Add(holding.InstrumentId, PaperSide.Sell, PaperReason.StopLoss);
            else if (signals.TryGetValue(holding.InstrumentId, out var signal) && SignalRules.PositionForScaledScore(signal.Score) < 0)
                Add(holding.InstrumentId, PaperSide.Sell, PaperReason.SignalSell);
        }

        var budget = account.Value * MaxPositionShare;
        var rank = 0;
        foreach (var (instrumentId, _) in signals
            .Where(s => s.Value.BuySince is DateTime since
                && closes.ContainsKey(s.Key)
                && account.Holdings.All(h => h.InstrumentId != s.Key)
                && !StoppedOutDuring(account, s.Key, since))
            .OrderByDescending(s => s.Value.Score).ThenBy(s => s.Key))
        {
            Add(instrumentId, PaperSide.Buy, PaperReason.SignalBuy, budget, rank++);
        }
    }

    /// <summary>True when the share was last sold by the stop during the present run of Buy readings.</summary>
    private static bool StoppedOutDuring(PaperAccount account, int instrumentId, DateTime buySince)
    {
        var lastSale = account.Trades.Where(t => t.InstrumentId == instrumentId && t.Side == PaperSide.Sell).MaxBy(t => t.Date);
        return lastSale?.Reason == PaperReason.StopLoss && lastSale.Date >= buySince;
    }

    /// <summary>
    /// A split rescales a share's whole price history. <paramref name="priceNow"/> is today's stored price for the
    /// holding's last day: when it no longer matches, the holding is rescaled the same way.
    /// </summary>
    public static void Rescale(PaperAccount account, PaperHolding holding, decimal priceNow, DateTime day)
    {
        var factor = priceNow / holding.LastPrice;
        // Anything smaller is a correction by the source, which the split adjustment never makes
        if (!StockSplitAdjuster.IsJump(factor))
            return;

        var exact = holding.Shares / factor;
        // Stored prices are rounded, so 500 shares can come out as 499.9999
        holding.Shares = (int)(exact + 0.001m);
        account.Cash += Math.Max(0, exact - holding.Shares) * priceNow;
        holding.Cost *= factor;
        holding.LastPrice = priceNow;
        if (holding.Shares == 0)
        {
            account.Holdings.Remove(holding);
            foreach (var order in account.Orders.Where(o => o.InstrumentId == holding.InstrumentId).ToList())
                account.Orders.Remove(order);
        }
        account.Trades.Add(new PaperTrade
        {
            InstrumentId = holding.InstrumentId,
            Date = day,
            Side = PaperSide.Split,
            Reason = PaperReason.Split,
            Shares = holding.Shares,
            Price = priceNow,
        });
    }
}
