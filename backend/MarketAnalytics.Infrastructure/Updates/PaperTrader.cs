using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MarketAnalytics.Application.DTOs;
using MarketAnalytics.Application.Interfaces.IRepositories;
using MarketAnalytics.Application.Interfaces.Services;
using MarketAnalytics.Application.Services;
using MarketAnalytics.Domain.Entities;
using MarketAnalytics.Domain.Enums;
using MarketAnalytics.Domain.ValueObjects;
using MarketAnalytics.Infrastructure.Data;

namespace MarketAnalytics.Infrastructure.Updates;

/// <summary>
/// Keeps the paper account: after each price update, works out every trading day not yet recorded, using only prices
/// up to that day. A recorded day is never worked out again (docs/plans/paper-trading.md).
/// </summary>
public class PaperTrader
{
    private const string BenchmarkSymbol = "KMI30";

    // Pakistan has no daylight saving. PSX closes by 4:30 pm; the source has the final closes by 6 pm
    private static readonly TimeSpan PakistanOffset = TimeSpan.FromHours(5);
    private const int FinalPricesHour = 18;

    /// <summary>
    /// Later trading days a day waits for a share with no price yet before it counts as not traded. As long as the
    /// price update may hold back a price that jumped.
    /// </summary>
    private const int WaitTradingDays = StockSplitAdjuster.Window - 1;

    private readonly ApplicationDbContext _dbContext;
    private readonly IPricePointRepository _prices;
    private readonly IIndicatorCalculationService _indicators;
    private readonly PaperTradingEngine _engine;
    private readonly ILogger<PaperTrader> _logger;

    public PaperTrader(
        ApplicationDbContext dbContext,
        IPricePointRepository prices,
        IIndicatorCalculationService indicators,
        PaperTradingEngine engine,
        ILogger<PaperTrader> logger)
    {
        _dbContext = dbContext;
        _prices = prices;
        _indicators = indicators;
        _engine = engine;
        _logger = logger;
    }

    /// <summary>Brings the account up to date, opening it on the first run. Returns the number of days recorded.</summary>
    public async Task<int> RunAsync(DateTime? utcNow = null, CancellationToken cancellationToken = default)
    {
        var now = utcNow ?? DateTime.UtcNow;
        try
        {
            return await UpdateAsync(now, cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // The Worker and the refresh button can run at the same moment; the other one's days are now saved,
            // so a second pass finds only what is still missing
            _logger.LogWarning(ex, "Updating the paper account clashed with another writer; retrying once");
            return await UpdateAsync(now, cancellationToken);
        }
    }

    private async Task<int> UpdateAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        // Start clean: an earlier step's failed save must not be saved with this one
        _dbContext.ChangeTracker.Clear();
        var account = await _dbContext.PaperAccounts
            .Include(a => a.Holdings).Include(a => a.Orders).Include(a => a.Trades)
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken);

        var symbols = TrackedStocks.All.Select(s => s.Symbol).ToList();
        // A share taken off the list is still valued and sold, but not bought again
        var owned = account is null ? new List<int>() : account.Holdings.Select(h => h.InstrumentId).Union(account.Orders.Select(o => o.InstrumentId)).ToList();
        var instruments = await _dbContext.Instruments.AsNoTracking()
            .Where(i => (i.IsActive && (i.Symbol == BenchmarkSymbol || symbols.Contains(i.Symbol))) || owned.Contains(i.Id))
            .ToListAsync(cancellationToken);
        var benchmark = instruments.SingleOrDefault(i => i.Symbol == BenchmarkSymbol);
        if (benchmark is null)
        {
            _logger.LogWarning("The paper account needs {Symbol} for its trading days; nothing recorded", BenchmarkSymbol);
            return 0;
        }

        // An index price that jumped is a source error not yet corrected: its days wait like a share's, and are left
        // out when the index came back
        var indexPrices = StockSplitAdjuster.WithoutUnconfirmedJump(await LoadAsync(benchmark.Id, cancellationToken));
        var wrong = StockSplitAdjuster.BetweenJumps(indexPrices);
        var index = indexPrices.Where((_, i) => !wrong.Contains(i)).ToList();
        var final = LastFinalDate(utcNow);
        var finalDays = index.Select(p => p.DateTime.Date).Where(d => d <= final).ToList();
        var days = finalDays.Where(d => account is null || d > account.LastDate).ToList();
        if (days.Count == 0)
            return 0;

        var shares = new Dictionary<int, ShareHistory>();
        foreach (var instrument in instruments.Where(i => i.Symbol != BenchmarkSymbol))
            shares[instrument.Id] = new ShareHistory(await LoadAsync(instrument.Id, cancellationToken), _indicators, mayBuy: instrument.IsActive && symbols.Contains(instrument.Symbol));

        // A share taken off the list never makes the account wait: its source may be gone for good
        var ids = instruments.Where(i => i.IsActive && (i.Symbol == BenchmarkSymbol || symbols.Contains(i.Symbol))).Select(i => i.Id).ToList();
        bool WaitsForPrice(DateTime day) =>
            finalDays.Count(d => d > day) < WaitTradingDays && shares.Any(s => ids.Contains(s.Key) && !s.Value.HasPrice(day));

        // The account opens on the latest day that need not wait, so a suspended share can't keep it from opening
        if (account is null)
            days = days.Where(d => !WaitsForPrice(d)).TakeLast(1).ToList();
        var lastDownloads = await _dbContext.DataUpdateLogs
            .Where(l => ids.Contains(l.InstrumentId) && l.Status == UpdateStatus.Success)
            .GroupBy(l => l.InstrumentId)
            .Select(g => new { Id = g.Key, At = g.Max(l => l.CreatedAt) })
            .ToDictionaryAsync(l => l.Id, l => l.At, cancellationToken);

        var indexCloses = index.ToDictionary(p => p.DateTime.Date, p => p.Price);
        var recorded = 0;
        foreach (var day in days)
        {
            // A failed download is not a suspended share: recording the day without its price could never be put right
            var notDownloaded = instruments.Where(i => ids.Contains(i.Id) && !(lastDownloads.TryGetValue(i.Id, out var at) && at >= PricesFinalAt(day))).ToList();
            if (notDownloaded.Count > 0)
            {
                _logger.LogWarning("The paper account waits: no successful download since the close of {Date:yyyy-MM-dd} for {Symbols}",
                    day, string.Join(", ", notDownloaded.Select(i => i.Symbol)));
                break;
            }

            if (WaitsForPrice(day))
            {
                _logger.LogInformation("The paper account waits for every share's price for {Date:yyyy-MM-dd}", day);
                break;
            }

            if (account is null)
            {
                account = PaperTradingEngine.Open(Utc(day));
                _dbContext.PaperAccounts.Add(account);
            }
            if (recorded == 0)
            {
                foreach (var holding in account.Holdings.ToList())
                {
                    if (shares.GetValueOrDefault(holding.InstrumentId)?.CloseOn(holding.LastDate.Date) is decimal priceNow)
                        PaperTradingEngine.Rescale(account, holding, priceNow, Utc(day));
                }
            }

            var closes = shares.Where(s => s.Value.UsableClose(day) is not null).ToDictionary(s => s.Key, s => s.Value.UsableClose(day)!.Value);
            var signals = shares.Where(s => s.Value.SignalOn(day) is not null).ToDictionary(s => s.Key, s => s.Value.SignalOn(day)!);
            _engine.Step(account, Utc(day), closes, signals, indexCloses[day]);
            recorded++;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        if (recorded > 0)
            _logger.LogInformation("Recorded {Count} trading days for the paper account", recorded);
        return recorded;
    }

    /// <summary>The latest date whose closing prices are final.</summary>
    public static DateTime LastFinalDate(DateTime utcNow)
    {
        var pakistan = utcNow + PakistanOffset;
        return pakistan.Hour >= FinalPricesHour ? pakistan.Date : pakistan.Date.AddDays(-1);
    }

    /// <summary>The moment (UTC) from which a day's closing prices are final.</summary>
    private static DateTime PricesFinalAt(DateTime day) => Utc(day).AddHours(FinalPricesHour) - PakistanOffset;

    private Task<List<PriceDataPoint>> LoadAsync(int instrumentId, CancellationToken cancellationToken) =>
        PriceHistory.LoadDailyAsync(_prices, payouts: null, instrumentId, cancellationToken: cancellationToken);

    private static DateTime Utc(DateTime date) => DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);

    /// <summary>A share's closes, and its steady signal on each day.</summary>
    private sealed class ShareHistory
    {
        private readonly Dictionary<DateTime, (decimal Close, bool Usable)> _closes = new();
        private readonly Dictionary<DateTime, PaperSignal> _signals = new();

        public ShareHistory(List<PriceDataPoint> prices, IIndicatorCalculationService indicators, bool mayBuy)
        {
            var wrong = StockSplitAdjuster.BetweenJumps(prices);
            for (int i = 0; i < prices.Count; i++)
            {
                var jumped = i > 0 && StockSplitAdjuster.IsJump(prices[i].Price / prices[i - 1].Price);
                _closes[prices[i].DateTime.Date] = (prices[i].Price, !jumped && !wrong.Contains(i));
            }

            var daily = SignalHistory.TechnicalScores(indicators, prices);
            var steady = SignalRules.SteadyScores(daily.Select(d => d.Score).ToList(), BacktestService.MaxTechnicalScore);
            DateTime? buySince = null;
            for (int i = 0; i < daily.Count; i++)
            {
                var date = daily[i].Date.Date;
                buySince = mayBuy && SignalRules.PositionForScaledScore(steady[i]) > 0 ? buySince ?? date : null;
                _signals[date] = new PaperSignal(steady[i], buySince);
            }
        }

        public bool HasPrice(DateTime day) => _closes.ContainsKey(day);
        public decimal? CloseOn(DateTime day) => _closes.TryGetValue(day, out var c) ? c.Close : null;

        /// <summary>
        /// Null as well when the move is more than PSX allows in a day (a source error or an unadjusted split), and on
        /// the days up to the next such move when that comes within a few days.
        /// </summary>
        public decimal? UsableClose(DateTime day) => _closes.TryGetValue(day, out var c) && c.Usable ? c.Close : null;
        public PaperSignal? SignalOn(DateTime day) => _signals.GetValueOrDefault(day);
    }

    /// <summary>Changes the cost of later trades. Returns false before the account is open.</summary>
    public async Task<bool> SetFeeAsync(decimal feePercent, CancellationToken cancellationToken = default)
    {
        if (feePercent is < 0 or > PaperTradingEngine.MaxFeePercent)
            throw new ArgumentOutOfRangeException(nameof(feePercent));
        var account = await _dbContext.PaperAccounts.SingleOrDefaultAsync(cancellationToken);
        if (account is null)
            return false;
        account.FeePercent = feePercent;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<PaperTradingDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var account = await _dbContext.PaperAccounts.AsNoTracking()
            .Include(a => a.Holdings).ThenInclude(h => h.Instrument)
            .Include(a => a.Orders).ThenInclude(o => o.Instrument)
            .Include(a => a.Trades).ThenInclude(t => t.Instrument)
            .Include(a => a.Days)
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken);

        var dto = new PaperTradingDto
        {
            StartCash = PaperTradingEngine.StartCash,
            FeePercent = PaperTradingEngine.DefaultFeePercent,
            MaxFeePercent = PaperTradingEngine.MaxFeePercent,
            Symbols = TrackedStocks.All.Select(s => s.Symbol).ToList(),
        };
        if (account is null)
            return dto;

        var days = account.Days.OrderBy(d => d.Date).ToList();
        var sales = account.Trades.Where(t => t.Side == PaperSide.Sell).ToList();
        dto.Started = true;
        dto.StartDate = account.StartDate;
        dto.LastDate = account.LastDate;
        dto.StartCash = account.StartCash;
        dto.FeePercent = account.FeePercent;
        dto.Value = account.Value;
        dto.Cash = account.Cash;
        dto.Unsettled = account.Unsettled;
        dto.Change = (account.Value / account.StartCash - 1) * 100;
        dto.BenchmarkValue = account.BenchmarkValue;
        dto.BenchmarkChange = (account.BenchmarkValue / account.StartCash - 1) * 100;
        dto.WorstFall = WorstFall(days.Select(d => d.Value));
        dto.BenchmarkWorstFall = WorstFall(days.Select(d => d.BenchmarkValue));
        dto.FeesPaid = account.Trades.Sum(t => t.Fee);
        dto.CompletedSales = sales.Count;
        dto.ProfitableSales = sales.Count(t => t.Profit > 0);
        dto.Holdings = account.Holdings.Select(ToDto).OrderByDescending(h => h.Value).ToList();
        dto.Orders = account.Orders.OrderBy(o => o.Side == PaperSide.Sell ? 0 : 1).ThenBy(o => o.Rank)
            .Select(o => new PaperOrderDto { Symbol = o.Instrument.Symbol, Side = o.Side, Reason = o.Reason, DecidedOn = o.DecidedOn }).ToList();
        dto.Trades = account.Trades.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
            .Select(t => new PaperTradeDto
            {
                Date = t.Date, Symbol = t.Instrument.Symbol, Side = t.Side, Reason = t.Reason,
                Shares = t.Shares, Price = t.Price, Fee = t.Fee, Profit = t.Profit,
            }).ToList();
        dto.Days = days.Select(d => new PaperDayDto { Date = d.Date, Value = d.Value, BenchmarkValue = d.BenchmarkValue }).ToList();
        return dto;
    }

    private static PaperHoldingDto ToDto(PaperHolding holding)
    {
        var paid = holding.Shares * holding.Cost + holding.BuyFee;
        var value = holding.Shares * holding.LastPrice;
        return new PaperHoldingDto
        {
            Symbol = holding.Instrument.Symbol,
            Name = holding.Instrument.Name,
            Shares = holding.Shares,
            Cost = holding.Cost,
            BoughtOn = holding.BoughtOn,
            Price = holding.LastPrice,
            PriceDate = holding.LastDate,
            Value = value,
            Profit = value - paid,
            ProfitPercent = (value / paid - 1) * 100,
        };
    }

    private static decimal WorstFall(IEnumerable<decimal> values)
    {
        decimal high = 0, worst = 0;
        foreach (var value in values)
        {
            high = Math.Max(high, value);
            worst = Math.Min(worst, (value / high - 1) * 100);
        }
        return worst;
    }
}
