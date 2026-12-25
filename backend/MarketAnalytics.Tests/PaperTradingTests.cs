using MarketAnalytics.Api.Controllers;
using MarketAnalytics.Application.DTOs;
using MarketAnalytics.Application.Interfaces.Services;
using MarketAnalytics.Application.Services;
using MarketAnalytics.Domain.Entities;
using MarketAnalytics.Domain.Enums;
using MarketAnalytics.Domain.ValueObjects;
using MarketAnalytics.Infrastructure.Data;
using MarketAnalytics.Infrastructure.DataFetchers;
using MarketAnalytics.Infrastructure.Repositories;
using MarketAnalytics.Infrastructure.Updates;
using MarketAnalytics.Worker;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketAnalytics.Tests;

public class PaperTradingTests
{
    private const int A = 1, B = 2;
    private static readonly DateTime Day0 = new(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Runs the engine a day at a time with prices and signals given by the test.</summary>
    private sealed class Run(ITradeBroker? broker = null)
    {
        private readonly PaperTradingEngine _engine = new(broker ?? new PaperBroker());
        private int _day;
        public PaperAccount Account { get; } = PaperTradingEngine.Open(Day0);

        public void Day(decimal? a, double scoreA = 0, int? buySince = null, decimal? b = null, double? scoreB = null, decimal index = 100)
        {
            var closes = new Dictionary<int, decimal>();
            if (a is decimal pa) closes[A] = pa;
            if (b is decimal pb) closes[B] = pb;
            PaperSignal Signal(double score) => new(score, score >= 20 ? Day0.AddDays(buySince ?? 0) : null);
            var signals = new Dictionary<int, PaperSignal> { [A] = Signal(scoreA) };
            if (scoreB is double s) signals[B] = Signal(s);
            _engine.Step(Account, Day0.AddDays(_day++), closes, signals, index);
        }

        public PaperHolding? Held(int id = A) => Account.Holdings.SingleOrDefault(h => h.InstrumentId == id);
    }

    [Fact]
    public void Buy_IsDecidedAtOneCloseAndFilledAtTheNextForATenthOfTheAccount()
    {
        var run = new Run();
        run.Day(100, scoreA: 40);
        Assert.Empty(run.Account.Holdings);
        Assert.Equal(PaperSide.Buy, Assert.Single(run.Account.Orders).Side);

        run.Day(110, scoreA: 40);

        // 100,000 / (110 x 1.005) = 904.57
        var holding = run.Held()!;
        Assert.Equal(904, holding.Shares);
        Assert.Equal(110, holding.Cost);
        Assert.Equal(904 * 110 * 0.005m, Assert.Single(run.Account.Trades).Fee);
        Assert.Equal(1_000_000 - 904 * 110 * 1.005m, run.Account.Cash);
        Assert.Empty(run.Account.Orders);

        // Still a Buy, but it never adds to a holding
        run.Day(105, scoreA: 80);
        Assert.Empty(run.Account.Orders);
    }

    [Fact]
    public void Hold_NeitherBuysNorSells()
    {
        var run = new Run();
        run.Day(100, scoreA: 19);
        Assert.Empty(run.Account.Orders);
        run.Day(100, scoreA: 40);
        run.Day(100, scoreA: 0);
        run.Day(100, scoreA: -19);
        Assert.NotNull(run.Held());
        Assert.Empty(run.Account.Orders);
    }

    [Fact]
    public void Sale_PaysOutTheNextDayAndTheProfitCountsBothFees()
    {
        var run = new Run();
        run.Day(100, scoreA: 40);
        run.Day(100, scoreA: 0);
        var cash = run.Account.Cash;
        var shares = run.Held()!.Shares;
        run.Day(120, scoreA: -40);
        run.Day(120, scoreA: -40);

        var received = shares * 120 * 0.995m;
        Assert.Empty(run.Account.Holdings);
        Assert.Equal(cash, run.Account.Cash);
        Assert.Equal(received, run.Account.Unsettled);
        Assert.Equal(cash + received, run.Account.Value);
        var sale = run.Account.Trades[^1];
        Assert.Equal((PaperSide.Sell, PaperReason.SignalSell), (sale.Side, sale.Reason));
        Assert.Equal(received - shares * 100 * 1.005m, sale.Profit);

        run.Day(120);
        Assert.Equal(0, run.Account.Unsettled);
        Assert.Equal(cash + received, run.Account.Cash);
    }

    [Fact]
    public void UnsettledMoney_CannotBuyOnTheDayOfTheSale()
    {
        var run = new Run();
        run.Account.Cash = 0;
        run.Account.Holdings.Add(new PaperHolding { InstrumentId = A, Shares = 1000, Cost = 100, LastPrice = 100, LastDate = Day0 });
        // One close decides both: sell A, buy B
        run.Day(100, scoreA: -40, b: 50, scoreB: 40);
        run.Day(100, scoreA: -40, b: 50, scoreB: 40);
        Assert.Null(run.Held(B));
        run.Day(100, b: 50, scoreB: 40);
        Assert.NotNull(run.Held(B));
    }

    [Fact]
    public void StopLoss_SellsAtTenPercentDownAndWaitsForAFreshBuy()
    {
        var run = new Run();
        run.Day(100, scoreA: 40);
        run.Day(100, scoreA: 40);
        run.Day(90.01m, scoreA: 40);
        Assert.Empty(run.Account.Orders);
        run.Day(90, scoreA: 40);
        Assert.Equal(PaperReason.StopLoss, Assert.Single(run.Account.Orders).Reason);
        run.Day(89, scoreA: 40);
        Assert.Null(run.Held());

        // The same run of Buy readings doesn't buy it straight back; a new run does
        Assert.Empty(run.Account.Orders);
        run.Day(89, scoreA: 40);
        Assert.Empty(run.Account.Orders);
        run.Day(89, scoreA: 0);
        run.Day(89, scoreA: 40, buySince: 7);
        Assert.Equal(PaperSide.Buy, Assert.Single(run.Account.Orders).Side);
    }

    [Fact]
    public void NoPrice_ASaleWaitsAndAPurchaseIsDropped()
    {
        var run = new Run();
        run.Day(100, scoreA: 40, b: 50, scoreB: 40);
        run.Day(100, scoreA: 0, b: null);
        Assert.Null(run.Held(B));
        Assert.Empty(run.Account.Orders);

        run.Day(100, scoreA: -40);
        run.Day(null);
        Assert.NotNull(run.Held());
        Assert.Single(run.Account.Orders);
        // The suspended share keeps its last value
        Assert.Equal(run.Account.Cash + run.Held()!.Shares * 100, run.Account.Value);
        run.Day(95);
        Assert.Null(run.Held());
        Assert.Equal(95, run.Account.Trades[^1].Price);
    }

    [Fact]
    public void Cash_GoesToTheStrongestSignalFirst()
    {
        var run = new Run();
        run.Account.Cash = 100;
        run.Account.Holdings.Add(new PaperHolding { InstrumentId = 9, Shares = 10_000, Cost = 100, LastPrice = 100, LastDate = Day0 });
        run.Day(60, scoreA: 30, b: 60, scoreB: 70);
        run.Day(60, scoreA: 30, b: 60, scoreB: 70);
        Assert.NotNull(run.Held(B));
        Assert.Null(run.Held(A));
        Assert.True(run.Account.Cash >= 0);
    }

    private sealed class HalfBroker : ITradeBroker
    {
        public BrokerFill? Execute(BrokerOrder order, decimal close, decimal feePercent) =>
            order.Side == PaperSide.Buy ? new(order.Shares, close, 0) : new((order.Shares + 1) / 2, close, 0);
    }

    [Fact]
    public void PartialSale_KeepsSellingTheRest()
    {
        var run = new Run(new HalfBroker());
        run.Account.FeePercent = 0;
        run.Day(100, scoreA: 40);
        run.Day(100);
        Assert.Equal(1000, run.Held()!.Shares);
        run.Day(100, scoreA: -40);
        run.Day(100);
        Assert.Equal(500, run.Held()!.Shares);
        Assert.Single(run.Account.Orders);
        run.Day(100);
        Assert.Equal(250, run.Held()!.Shares);
    }

    [Fact]
    public void Benchmark_BuysAtTheSecondCloseForTheSameCost()
    {
        var run = new Run();
        run.Day(100, index: 100);
        run.Day(100, index: 200);
        Assert.Equal(995_000, run.Account.BenchmarkValue);
        run.Day(100, index: 220);
        Assert.Equal(1_094_500, run.Account.BenchmarkValue);
        Assert.Equal(new[] { 1_000_000m, 995_000m, 1_094_500m }, run.Account.Days.Select(d => d.BenchmarkValue));
    }

    [Fact]
    public void Split_RescalesTheHoldingWithoutChangingItsWorth()
    {
        var account = PaperTradingEngine.Open(Day0);
        var holding = new PaperHolding { InstrumentId = A, Shares = 101, Cost = 480, LastPrice = 500, LastDate = Day0 };
        account.Holdings.Add(holding);
        var before = account.Value;

        // A corrected price is not a split
        PaperTradingEngine.Rescale(account, holding, 520, Day0.AddDays(1));
        Assert.Equal((101, 500m), (holding.Shares, holding.LastPrice));
        Assert.Empty(account.Trades);

        // 5 for 2: 252.5 shares, the half paid in cash
        PaperTradingEngine.Rescale(account, holding, 200, Day0.AddDays(1));
        Assert.Equal(252, holding.Shares);
        Assert.Equal(192, holding.Cost);
        Assert.Equal(before, account.Value);
        Assert.Equal(PaperSide.Split, Assert.Single(account.Trades).Side);
    }

    [Fact]
    public void ADayIsNeverWorkedOutTwice()
    {
        var engine = new PaperTradingEngine(new PaperBroker());
        var account = PaperTradingEngine.Open(Day0);
        void Step() => engine.Step(account, Day0, new Dictionary<int, decimal>(), new Dictionary<int, PaperSignal>(), 100);
        Step();
        Assert.Throws<InvalidOperationException>(Step);
    }

    [Theory]
    [InlineData(12, 4)]  // 5 pm in Pakistan: today's prices are not final
    [InlineData(13, 5)]  // 6 pm
    [InlineData(20, 5)]  // 1 am the next day
    public void PricesAreFinalFromSixInTheEveningInPakistan(int utcHour, int day) =>
        Assert.Equal(new DateTime(2026, 1, day), PaperTrader.LastFinalDate(new DateTime(2026, 1, 5, utcHour, 0, 0, DateTimeKind.Utc)));

    // ---- The daily run against a database ----

    private const int History = 300;
    private static DateTime Date(int day) => Day0.AddDays(day - History);
    private static DateTime Evening(int day) => Date(day).AddHours(15);

    private sealed class Store
    {
        private readonly DbContextOptions<ApplicationDbContext> _options =
            new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        public Store()
        {
            using var db = Db();
            db.Instruments.Add(new Instrument { Id = 100, Symbol = "KMI30", Type = InstrumentType.StockIndex });
            db.Instruments.AddRange(TrackedStocks.All.Select(s => new Instrument { Id = s.Id, Symbol = s.Symbol, Type = InstrumentType.Stock }));
            db.SaveChanges();
            for (int day = 0; day <= History; day++) AddDay(day);
        }

        public ApplicationDbContext Db(IInterceptor? interceptor = null) => new(interceptor is null
            ? _options
            : new DbContextOptionsBuilder<ApplicationDbContext>(_options).AddInterceptors(interceptor).Options);
        public static decimal Rising(int day) => 100 + day * 0.5m;

        /// <summary>A price for the index and every share: GHNI rises steadily, the others fall.</summary>
        public void AddDay(int day, string? without = null)
        {
            using var db = Db();
            foreach (var i in db.Instruments.AsNoTracking().ToList().Where(i => i.Symbol != without))
                db.PricePoints.Add(new PricePoint { InstrumentId = i.Id, DateTime = Date(day), Price = i.Symbol is "GHNI" or "KMI30" ? Rising(day) : 500 - day });
            db.SaveChanges();
        }

        public void LogDownloads(int day, string? failed = null)
        {
            using var db = Db();
            foreach (var i in db.Instruments.AsNoTracking().ToList())
                db.DataUpdateLogs.Add(new DataUpdateLog { InstrumentId = i.Id, CreatedAt = Evening(day), Status = i.Symbol == failed ? UpdateStatus.Failed : UpdateStatus.Success });
            db.SaveChanges();
        }

        /// <summary>Downloads (all of them successful unless one is named) and then the daily run.</summary>
        public async Task<int> Run(int day, string? failed = null)
        {
            LogDownloads(day, failed);
            using var db = Db();
            return await Trader(db).RunAsync(Evening(day));
        }

        public PaperTrader Trader(ApplicationDbContext db) =>
            new(db, new PricePointRepository(db), new IndicatorCalculationService(), new PaperTradingEngine(new PaperBroker()), NullLogger<PaperTrader>.Instance);
    }

    [Fact]
    public async Task Run_OpensOnTheLatestDayThenBuysOnlyTheRisingShareOnTheNext()
    {
        var store = new Store();
        Assert.Equal(1, await store.Run(History));
        // Nothing new: a second run (the Worker after the button) records nothing
        Assert.Equal(0, await store.Run(History));
        store.AddDay(History + 1);
        Assert.Equal(1, await store.Run(History + 1));

        using var db = store.Db();
        var dto = await store.Trader(db).GetAsync();
        Assert.True(dto.Started);
        Assert.Equal(Date(History), dto.StartDate);
        var holding = Assert.Single(dto.Holdings);
        Assert.Equal("GHNI", holding.Symbol);
        Assert.Equal(Store.Rising(History + 1), holding.Cost);
        Assert.Equal(2, dto.Days.Count);
        Assert.Equal(dto.Value, dto.Cash + holding.Value);
        Assert.Equal(-0.5m, dto.BenchmarkWorstFall);
    }

    [Fact]
    public async Task Run_CatchingUpGivesTheSameRecordAsRunningDaily()
    {
        var (daily, late) = (new Store(), new Store());
        await daily.Run(History);
        await late.Run(History);
        for (int day = History + 1; day <= History + 5; day++)
        {
            daily.AddDay(day);
            late.AddDay(day);
            await daily.Run(day);
        }
        Assert.Equal(5, await late.Run(History + 5));

        Assert.Equal(await Values(daily), await Values(late));

        static async Task<List<decimal>> Values(Store store)
        {
            using var db = store.Db();
            return await db.Set<PaperDay>().OrderBy(d => d.Date).Select(d => d.Value).ToListAsync();
        }
    }

    [Fact]
    public async Task Run_WaitsForAMissingSharePriceButNotForever()
    {
        var store = new Store();
        await store.Run(History);
        store.AddDay(History + 1, without: "MEBL");
        Assert.Equal(0, await store.Run(History + 1));
        // A long holiday is no reason to stop waiting; four later trading days are
        Assert.Equal(0, await store.Run(History + 12));
        for (int day = History + 2; day <= History + 5; day++)
        {
            store.AddDay(day);
            Assert.Equal(day == History + 5 ? 5 : 0, await store.Run(day + 10));
        }
    }

    [Fact]
    public async Task Run_OpensThoughAShareIsSuspended()
    {
        var store = new Store();
        for (int day = History + 1; day <= History + 6; day++) store.AddDay(day, without: "MEBL");
        // The latest day with four trading days after it
        Assert.Equal(1, await store.Run(History + 6));
        using (var db = store.Db())
            Assert.Equal(Date(History + 2), (await store.Trader(db).GetAsync()).StartDate);
        store.AddDay(History + 7, without: "MEBL");
        Assert.Equal(1, await store.Run(History + 7));
    }

    [Fact]
    public async Task Run_LeavesOutDaysOnWhichTheIndexWasWrong()
    {
        var store = new Store();
        await store.Run(History);
        for (int day = History + 1; day <= History + 8; day++) store.AddDay(day);
        using (var db = store.Db())
        {
            foreach (var p in db.PricePoints.Where(p => p.InstrumentId == 100 && (p.DateTime == Date(History + 2) || p.DateTime == Date(History + 3)))) p.Price *= 2;
            db.SaveChanges();
        }
        Assert.Equal(6, await store.Run(History + 8));
        using var after = store.Db();
        Assert.True((await store.Trader(after).GetAsync()).BenchmarkChange < 5);
    }

    [Fact]
    public async Task Run_WaitsWhenTheIndexJumped()
    {
        var store = new Store();
        await store.Run(History);
        store.AddDay(History + 1);
        SetIndex(Store.Rising(History + 1) * 2);
        Assert.Equal(0, await store.Run(History + 1));
        // The next update reads the day again and corrects it
        SetIndex(Store.Rising(History + 1));
        Assert.Equal(1, await store.Run(History + 1));

        void SetIndex(decimal price)
        {
            using var db = store.Db();
            db.PricePoints.Single(p => p.InstrumentId == 100 && p.DateTime == Date(History + 1)).Price = price;
            db.SaveChanges();
        }
    }

    [Fact]
    public async Task Run_WaitsForAFailedDownloadHoweverLongThenCatchesUp()
    {
        var store = new Store();
        await store.Run(History);
        for (int day = History + 1; day <= History + 7; day++) store.AddDay(day, without: "GHNI");
        Assert.Equal(0, await store.Run(History + 7, failed: "GHNI"));

        using (var db = store.Db())
        {
            for (int day = History + 1; day <= History + 7; day++)
                db.PricePoints.Add(new PricePoint { InstrumentId = 14, DateTime = Date(day), Price = Store.Rising(day) });
            db.SaveChanges();
        }
        Assert.Equal(7, await store.Run(History + 7));
        using var after = store.Db();
        Assert.Equal(Date(History + 1), (await store.Trader(after).GetAsync()).Holdings.Single().BoughtOn);
    }

    [Fact]
    public void APriceThatJumpedWaitsUntilASplitCanBeToldFromAGlitch()
    {
        List<PriceDataPoint> Prices(params decimal[] values) => values.Select((v, i) => new PriceDataPoint(Day0.AddDays(i), v)).ToList();
        decimal[] Stored(params decimal[] values) =>
            StockSplitAdjuster.Adjust(StockSplitAdjuster.WithoutUnconfirmedJump(Prices(values))).Prices.Select(p => p.Price).ToArray();

        Assert.Equal(new[] { 100m, 100, 100 }, Stored(100, 100, 100, 50));
        Assert.Equal(new[] { 100m, 100, 100, 101 }, Stored(100, 100, 100, 50, 101));
        Assert.Equal(new[] { 100m, 100, 100 }, Stored(100, 100, 100, 50, 51, 50, 51));
        Assert.Equal(new[] { 50m, 50, 50, 50, 51, 50, 51, 52 }, Stored(100, 100, 100, 50, 51, 50, 51, 52));
        Assert.Equal(new[] { 100m, 100, 91 }, Stored(100, 100, 91));
        // The glitch is still out when the price comes back a little higher than it was
        Assert.Equal(new[] { 100m, 100, 100 }, Stored(100, 100, 100, 50, 107));

        // Millat Tractors, November 2003, one day at a time: two days of bad prices are never taken for a split
        decimal[] millat = { 69, 67.5m, 66.2m, 66.7m, 67, 170, 182.8m, 80.8m, 78, 80, 79.5m, 80.2m };
        for (int days = 1; days <= millat.Length; days++)
            Assert.Equal(millat.Take(days is > 5 and < 12 ? 5 : days), Stored(millat.Take(days).ToArray()));
    }

    [Fact]
    public void ASplitDuringAFastRunIsStillASplit()
    {
        var day = 0;
        var prices = new[] { 84m, 86, 90, 95, 100, 50, 51, 50, 51, 52 }.Select(p => new PriceDataPoint(Day0.AddDays(day++), p));
        var (adjusted, count) = StockSplitAdjuster.Adjust(prices);
        Assert.Equal(1, count);
        Assert.Equal(new[] { 42m, 43, 45, 47.5m, 50, 50, 51, 50, 51, 52 }, adjusted.Select(p => p.Price));

        // DG Khan Cement, December 2008: the same kind of fall over days the source leaves out is a real loss
        DateTime[] days = { new(2008, 12, 15), new(2008, 12, 16), new(2008, 12, 17), new(2008, 12, 18), new(2008, 12, 23), new(2008, 12, 24), new(2008, 12, 26), new(2008, 12, 29), new(2008, 12, 30) };
        var fall = new[] { 39.28m, 39.28m, 35.46m, 33.69m, 27.45m, 24.78m, 23.55m, 22.38m, 21.27m }.Select((p, i) => new PriceDataPoint(days[i], p));
        Assert.Equal(0, StockSplitAdjuster.Adjust(fall).Adjustments);
    }

    [Fact]
    public void Split_ThatLeavesNoWholeShareDropsItsWaitingSale()
    {
        var account = PaperTradingEngine.Open(Day0);
        var holding = new PaperHolding { InstrumentId = A, Shares = 3, Cost = 10, LastPrice = 10, LastDate = Day0 };
        account.Holdings.Add(holding);
        account.Orders.Add(new PaperOrder { InstrumentId = A, Side = PaperSide.Sell });
        PaperTradingEngine.Rescale(account, holding, priceNow: 100, Day0.AddDays(1));
        Assert.Empty(account.Holdings);
        Assert.Empty(account.Orders);
        Assert.Equal(PaperTradingEngine.StartCash + 30, account.Cash);
    }

    [Fact]
    public async Task Run_DoesNotTradeAtBadPricesThatLastTwoDays()
    {
        var store = new Store();
        await store.Run(History);
        for (int day = History + 1; day <= History + 7; day++) store.AddDay(day);
        using (var db = store.Db())
        {
            foreach (var p in db.PricePoints.Where(p => p.InstrumentId == 14 && (p.DateTime == Date(History + 1) || p.DateTime == Date(History + 2)))) p.Price *= 2;
            db.SaveChanges();
        }
        Assert.Equal(7, await store.Run(History + 7));
        using var after = store.Db();
        var trades = (await store.Trader(after).GetAsync()).Trades;
        Assert.NotEmpty(trades);
        Assert.All(trades, t => Assert.True(t.Date > Date(History + 3)));
    }

    /// <summary>Answers each address with its own prices, and with "not found" for anything else.</summary>
    private sealed class PriceSource(Dictionary<string, string> bodies) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(bodies.TryGetValue(request.RequestUri!.Host, out var body)
                ? new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(body) }
                : new HttpResponseMessage(System.Net.HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task PriceUpdate_ReadsTheIndexsLastDayAgainAndFollowsAHeldShareTakenOffTheList()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db = new ApplicationDbContext(options);
        db.Instruments.AddRange(
            new Instrument { Id = 1, Symbol = "KMI30", Type = InstrumentType.StockIndex, DataSourceType = DataSourceType.JsonApi, DataSourceUrl = "https://index.test/p" },
            new Instrument { Id = 2, Symbol = "HELD", Type = InstrumentType.Stock, IsActive = false, DataSourceType = DataSourceType.JsonApi, DataSourceUrl = "https://held.test/p" },
            new Instrument { Id = 3, Symbol = "GONE", Type = InstrumentType.Stock, IsActive = false, DataSourceType = DataSourceType.JsonApi, DataSourceUrl = "https://gone.test/p" });
        db.PricePoints.AddRange(
            new PricePoint { InstrumentId = 1, DateTime = Day0, Price = 100 },
            new PricePoint { InstrumentId = 1, DateTime = Day0.AddDays(1), Price = 101 });
        var account = PaperTradingEngine.Open(Day0);
        account.Holdings.Add(new PaperHolding { InstrumentId = 2, Shares = 10, Cost = 50, LastPrice = 50, LastDate = Day0, BoughtOn = Day0 });
        db.PaperAccounts.Add(account);
        // This share's last day was stored before the close; its final price jumped, so the day is held back
        db.Instruments.Add(new Instrument { Id = 4, Symbol = "JUMP", Type = InstrumentType.Stock, DataSourceType = DataSourceType.JsonApi, DataSourceUrl = "https://jump.test/p" });
        db.PricePoints.Add(new PricePoint { InstrumentId = 4, DateTime = Day0.AddDays(1), Price = 91 });
        db.SaveChanges();

        // The index's last stored day was read before the close; the day before it must stay as it was
        const string prices = "{\"response\":[{\"date\":\"2026-01-05\",\"price\":90},{\"date\":\"2026-01-06\",\"price\":103}]}";
        const string jump = "{\"response\":[{\"date\":\"2026-01-05\",\"price\":90},{\"date\":\"2026-01-06\",\"price\":45}]}";
        using var http = new HttpClient(new PriceSource(new() { ["index.test"] = prices, ["held.test"] = prices, ["gone.test"] = prices, ["jump.test"] = jump }));
        var updater = new MarketDataUpdater(db,
            new InstrumentDataFetcherFactory(
                new JsonApiDataFetcher(http, NullLogger<JsonApiDataFetcher>.Instance),
                new HtmlScraperDataFetcher(http, NullLogger<HtmlScraperDataFetcher>.Instance),
                new CurrencyApiDataFetcher(http, NullLogger<CurrencyApiDataFetcher>.Instance)),
            new FundPayoutFetcher(http, NullLogger<FundPayoutFetcher>.Instance),
            new MarketActivityFetcher(http, NullLogger<MarketActivityFetcher>.Instance),
            NullLogger<MarketDataUpdater>.Instance);
        var results = await updater.UpdateAllAsync();

        Assert.Equal(new[] { "HELD", "JUMP", "KMI30" }, results.Select(r => r.Symbol));
        Assert.All(results, r => Assert.Null(r.Error));
        Assert.Equal(new[] { 100m, 103 }, db.PricePoints.Where(p => p.InstrumentId == 1).OrderBy(p => p.DateTime).Select(p => p.Price));
        Assert.Equal(new[] { 90m, 103 }, db.PricePoints.Where(p => p.InstrumentId == 2).OrderBy(p => p.DateTime).Select(p => p.Price));
        Assert.Equal(new[] { 90m }, db.PricePoints.Where(p => p.InstrumentId == 4).Select(p => p.Price));
    }

    [Fact]
    public async Task Run_NeverWaitsForAShareTakenOffTheList()
    {
        var store = new Store();
        await store.Run(History);
        using (var db = store.Db())
        {
            db.Instruments.Add(new Instrument { Id = 50, Symbol = "OLD", Type = InstrumentType.Stock, IsActive = false });
            db.PaperAccounts.Include(a => a.Holdings).Single().Holdings.Add(
                new PaperHolding { InstrumentId = 50, Shares = 10, Cost = 200, LastPrice = 200, LastDate = Date(History), BoughtOn = Date(History) });
            db.SaveChanges();
        }
        store.AddDay(History + 1, without: "OLD");
        Assert.Equal(1, await store.Run(History + 1, failed: "OLD"));
        using var after = store.Db();
        Assert.Contains((await store.Trader(after).GetAsync()).Holdings, h => h is { Symbol: "OLD", Price: 200 });
    }

    [Fact]
    public async Task Run_StillSellsAShareTakenOffTheList()
    {
        var store = new Store();
        await store.Run(History);
        using (var db = store.Db())
        {
            db.Instruments.Add(new Instrument { Id = 50, Symbol = "OLD", Type = InstrumentType.Stock, IsActive = false });
            for (int day = 0; day <= History + 2; day++)
                db.PricePoints.Add(new PricePoint { InstrumentId = 50, DateTime = Date(day), Price = 500 - day });
            var account = db.PaperAccounts.Include(a => a.Holdings).Single();
            account.Holdings.Add(new PaperHolding { InstrumentId = 50, Shares = 10, Cost = 200, LastPrice = 200, LastDate = Date(History), BoughtOn = Date(History) });
            db.SaveChanges();
        }
        store.AddDay(History + 1, without: "OLD");
        store.AddDay(History + 2, without: "OLD");
        await store.Run(History + 2);
        using var after = store.Db();
        Assert.Contains((await store.Trader(after).GetAsync()).Trades, t => t is { Symbol: "OLD", Side: PaperSide.Sell });
    }

    /// <summary>Lets another writer record first, then fails this save the way the unique index does.</summary>
    private sealed class OvertakenOnce(Func<Task> other) : SaveChangesInterceptor
    {
        private bool _done;
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData e, InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (_done) return result;
            _done = true;
            await other();
            throw new DbUpdateException("duplicate key value violates unique constraint");
        }
    }

    [Fact]
    public async Task Run_OvertakenByAnotherWriterRecordsNothingTwice()
    {
        var store = new Store();
        await store.Run(History);
        store.AddDay(History + 1);
        store.LogDownloads(History + 1);
        using (var db = store.Db(new OvertakenOnce(() => store.Run(History + 1))))
            Assert.Equal(0, await store.Trader(db).RunAsync(Evening(History + 1)));

        using var after = store.Db();
        Assert.Equal(2, after.Set<PaperDay>().Count());
        Assert.Equal(1, after.Set<PaperTrade>().Count());
        // The database refuses a second row for a day; the in-memory one used here doesn't enforce it
        Assert.Contains(after.Model.FindEntityType(typeof(PaperDay))!.GetIndexes(),
            i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { "AccountId", "Date" }));
    }

    [Fact]
    public async Task FeeEndpoint_RefusesABadCostAndAnAccountThatHasNotStarted()
    {
        var store = new Store();
        using var db = store.Db();
        var controller = new PaperTradingController(store.Trader(db));
        Assert.IsType<BadRequestObjectResult>(await controller.SetFee(new PaperFeeDto { FeePercent = 5.1m }, default));
        Assert.IsType<BadRequestObjectResult>(await controller.SetFee(new PaperFeeDto { FeePercent = -1 }, default));
        Assert.IsType<NotFoundObjectResult>(await controller.SetFee(new PaperFeeDto { FeePercent = 1 }, default));
        await store.Run(History);
        Assert.IsType<NoContentResult>(await controller.SetFee(new PaperFeeDto { FeePercent = 1 }, default));
    }

    [Fact]
    public async Task Run_DoesNotTradeAtAPriceThatMovedMoreThanPsxAllows()
    {
        var store = new Store();
        await store.Run(History);
        store.AddDay(History + 1);
        using (var db = store.Db())
        {
            var ghni = db.PricePoints.Single(p => p.InstrumentId == 14 && p.DateTime == Date(History + 1));
            ghni.Price /= 5;
            db.SaveChanges();
        }
        Assert.Equal(1, await store.Run(History + 1));
        using var after = store.Db();
        Assert.Empty((await store.Trader(after).GetAsync()).Holdings);
    }

    [Fact]
    public async Task Run_FollowsASplitInTheStoredPrices()
    {
        var store = new Store();
        await store.Run(History);
        store.AddDay(History + 1);
        await store.Run(History + 1);
        decimal before;
        int shares;
        using (var db = store.Db())
        {
            var account = db.PaperAccounts.Include(a => a.Holdings).Single();
            (before, shares) = (account.Value, account.Holdings.Single().Shares);
        }
        store.AddDay(History + 2);
        using (var db = store.Db())
        {
            // What the price update does after a 2-for-1 split; the price itself doesn't move on the day
            foreach (var p in db.PricePoints.Where(p => p.InstrumentId == 14)) p.Price /= 2;
            db.PricePoints.Single(p => p.InstrumentId == 14 && p.DateTime == Date(History + 2)).Price = Store.Rising(History + 1) / 2;
            db.SaveChanges();
        }
        await store.Run(History + 2);

        using var after = store.Db();
        var dto = await store.Trader(after).GetAsync();
        Assert.Equal(shares * 2, dto.Holdings.Single().Shares);
        Assert.Equal(before, dto.Value);
        Assert.Contains(dto.Trades, t => t.Side == PaperSide.Split);
        Assert.Equal(0, dto.CompletedSales);
    }

    [Fact]
    public async Task Fee_ChangesLaterTradesOnlyAndNeedsAnOpenAccount()
    {
        var store = new Store();
        using (var db = store.Db())
        {
            Assert.False(await store.Trader(db).SetFeeAsync(1));
            Assert.False((await store.Trader(db).GetAsync()).Started);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => store.Trader(db).SetFeeAsync(5.1m));
        }
        await store.Run(History);
        using (var db = store.Db())
            Assert.True(await store.Trader(db).SetFeeAsync(1));
        store.AddDay(History + 1);
        await store.Run(History + 1);
        using var after = store.Db();
        var trade = (await store.Trader(after).GetAsync()).Trades.Single();
        Assert.Equal(trade.Shares * trade.Price * 0.01m, trade.Fee);
    }

    [Fact]
    public async Task Worker_KeepsGoingWhenThePaperAccountFails()
    {
        var broken = new PaperTrader(null!, null!, null!, null!, NullLogger<PaperTrader>.Instance);
        await DataUpdateBackgroundService.RunPaperTradingAsync(broken, NullLogger.Instance, CancellationToken.None);
    }
}
