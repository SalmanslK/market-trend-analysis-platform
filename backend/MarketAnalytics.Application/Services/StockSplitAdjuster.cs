using MarketAnalytics.Domain.ValueObjects;

namespace MarketAnalytics.Application.Services;

/// <summary>
/// Company share prices come as traded, so a split, bonus issue or large payout looks like a crash (Lucky Cement's
/// 5-for-1 split in 2025: -80% in a day). PSX limits a share's daily move to 5-10%, so a bigger move between
/// consecutive trading days, from a level that was steady to a new level that stays steady, is one of those, and
/// earlier prices are rescaled to run through it. The source's older prices also carry glitches (a price that jumps
/// for a few days and comes back, or Rs 0.30 for a Rs 39 share); those fail the steadiness test and are left alone.
/// A share can also rise or fall 5-10% a day around a split, so a fall too big for the days it took, with no other
/// jump near it, needs no steady prices.
/// Only for company shares: funds have their payouts adjusted from the recorded list, and indices, gold and
/// currencies never jump so. Shared by the price update and the stock-rankings research.
/// </summary>
public static class StockSplitAdjuster
{
    public const decimal Down = 0.85m, Up = 1.18m;

    /// <summary>Penny shares can move a whole rupee (often more than 10%) in a day, so they are left alone.</summary>
    public const decimal MinPrice = 20m;

    /// <summary>A longer gap (a suspension, or the 2008 market freeze) can hide a real fall, so it is left alone.</summary>
    public static readonly TimeSpan MaxGap = TimeSpan.FromDays(7);

    /// <summary>Prices looked at on each side of a jump, and how far from their middle value the jump's ends may be.</summary>
    public const int Window = 5;
    private const decimal Steady = 0.10m;

    /// <summary>The most a PSX share may move in a day.</summary>
    private const decimal DailyLimit = 0.10m;

    /// <summary>Prices sorted by date with one-day spikes removed and rescaled across splits; the jumps rescaled.</summary>
    public static (List<PriceDataPoint> Prices, int Adjustments) Adjust(IEnumerable<PriceDataPoint> prices)
    {
        var sorted = PriceDataCleaner.RemoveSpikes(prices);
        var isSplit = new bool[sorted.Count];
        for (int i = 1; i < sorted.Count; i++)
        {
            var (before, after) = (sorted[i - 1], sorted[i]);
            var ratio = after.Price / before.Price;
            isSplit[i] = IsJump(ratio)
                && before.Price >= MinPrice
                && after.DateTime - before.DateTime <= MaxGap
                && ((IsTooBigAFall(before, after) && IsAlone(sorted, i))
                    || (IsSteady(sorted, Math.Max(0, i - Window), i, before.Price)
                        && IsSteady(sorted, i, Math.Min(sorted.Count, i + Window), after.Price)));
        }

        var result = new PriceDataPoint[sorted.Count];
        var factor = 1m;
        for (int i = sorted.Count - 1; i >= 0; i--)
        {
            result[i] = factor == 1m ? sorted[i] : new PriceDataPoint(sorted[i].DateTime, Math.Round(sorted[i].Price * factor, 6));
            if (i > 0 && isSplit[i])
                factor *= sorted[i].Price / sorted[i - 1].Price;
        }
        return (result.ToList(), isSplit.Count(s => s));
    }

    /// <summary>
    /// Leaves out the newest prices from a jump of more than PSX allows in a day, until <see cref="Window"/> prices
    /// exist from the jump on. Before that a split and a glitch of a few days look the same, and the paper account
    /// can't undo a split it has followed. <see cref="Adjust"/> looks at the same prices, so its decision then stays.
    /// </summary>
    public static List<PriceDataPoint> WithoutUnconfirmedJump(IEnumerable<PriceDataPoint> prices)
    {
        var sorted = PriceDataCleaner.RemoveSpikes(prices);
        // Repeated, because the good price after a glitch is a jump too: leaving out only that would keep the glitch
        while (true)
        {
            var jump = Math.Max(1, sorted.Count - Window + 1);
            while (jump < sorted.Count && !IsJump(sorted[jump].Price / sorted[jump - 1].Price))
                jump++;
            if (jump >= sorted.Count)
                return sorted;
            sorted.RemoveRange(jump, sorted.Count - jump);
        }
    }

    /// <summary>True for a change between two closes that is more than PSX allows in a day.</summary>
    public static bool IsJump(decimal ratio) => ratio < Down || ratio > Up;

    /// <summary>
    /// The prices between two jumps fewer than <see cref="Window"/> prices apart, the first jump's included: a source
    /// error that came back, for the prices <see cref="Adjust"/> left as they were.
    /// </summary>
    public static HashSet<int> BetweenJumps(IReadOnlyList<PriceDataPoint> prices)
    {
        var between = new HashSet<int>();
        var last = -1;
        for (int i = 1; i < prices.Count; i++)
        {
            if (!IsJump(prices[i].Price / prices[i - 1].Price))
                continue;
            if (last >= 0 && i - last < Window)
                between.UnionWith(Enumerable.Range(last, i - last));
            last = i;
        }
        return between;
    }

    /// <summary>
    /// True for a fall that the daily limit doesn't allow over the weekdays between the two prices. The source leaves out
    /// days, and two or three limit falls in a row are a real loss.
    /// </summary>
    private static bool IsTooBigAFall(PriceDataPoint before, PriceDataPoint after)
    {
        var lowest = before.Price;
        for (var day = before.DateTime.Date.AddDays(1); day <= after.DateTime.Date; day = day.AddDays(1))
        {
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                lowest *= 1 - DailyLimit;
        }
        return after.Price < lowest;
    }

    /// <summary>True when no other jump is among the prices looked at on each side of the one at i.</summary>
    private static bool IsAlone(List<PriceDataPoint> prices, int i)
    {
        for (int j = Math.Max(1, i - Window + 1); j < Math.Min(prices.Count, i + Window); j++)
        {
            if (j != i && IsJump(prices[j].Price / prices[j - 1].Price))
                return false;
        }
        return true;
    }

    /// <summary>True when the price sits within 10% of the middle of prices[from..to).</summary>
    private static bool IsSteady(List<PriceDataPoint> prices, int from, int to, decimal price)
    {
        var window = prices.Skip(from).Take(to - from).Select(p => p.Price).OrderBy(p => p).ToList();
        if (window.Count == 0)
            return false;
        var middle = window[window.Count / 2];
        return Math.Abs(price / middle - 1) <= Steady;
    }
}
