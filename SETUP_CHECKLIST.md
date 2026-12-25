# Setup Checklist - Market Analytics Platform

## Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| .NET SDK | 10.x | All projects target `net10.0` |
| Node.js | 20+ | Tested with 24.x |
| PostgreSQL | 16+ | Tested with 17.7 (portable binaries, see below) |
| EF Core tools | any | `dotnet tool install --global dotnet-ef` |

## 1. Database password (user secrets)

The Api and Worker share one user-secrets store, so set the connection string once:

```
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=MarketAnalytics;Username=postgres;Password=<your-password>" --project backend/MarketAnalytics.Api
```

## 2. PostgreSQL

### Option A: portable binaries (no admin rights, no Windows service)

1. Download the Windows x64 binaries zip from
   https://www.enterprisedb.com/download-postgresql-binaries (e.g. `postgresql-17.7-1-windows-x64-binaries.zip`)
   and extract it to `%LOCALAPPDATA%\Programs\postgresql-17` (it contains a `pgsql` folder).
2. Initialise a cluster once, using the same password as the user secret
   (put the password alone in a temporary file, then delete it):
   ```
   set PG=%LOCALAPPDATA%\Programs\postgresql-17\pgsql
   "%PG%\bin\initdb" -D "%PG%\data" -U postgres -A scram-sha-256 --pwfile=pw.txt -E UTF8 --locale=C
   ```
3. Start the server (needed after every reboot):
   ```
   "%PG%\bin\pg_ctl" -D "%PG%\data" -l "%PG%\postgres.log" start
   ```
   Stop it with `"%PG%\bin\pg_ctl" -D "%PG%\data" stop`. Check it with `"%PG%\bin\pg_isready" -h localhost`.
4. Create the database once:
   ```
   "%PG%\bin\psql" -h localhost -U postgres -c "CREATE DATABASE \"MarketAnalytics\";"
   ```

### Option B: regular installer

Install PostgreSQL from https://www.postgresql.org/download/windows/ (requires admin), set the `postgres`
password to match the user secret, and create the `MarketAnalytics` database.

## 3. Database schema

From the `backend` folder:

```
dotnet ef database update --project MarketAnalytics.Infrastructure --startup-project MarketAnalytics.Api
```

This creates the tables and seeds the instruments. After that, the API applies any new migrations itself when it
starts, so pulling new code needs no manual database step.

## 4. Load market data (Worker)

```
cd backend/MarketAnalytics.Worker
dotnet run
```

The Worker fetches data for every instrument on startup, then checks again every 6 hours while it keeps running (each
check only fetches what is new; indices publish after the close and fund NAVs in the evening or next morning).
The first run loads about a year of history: from sarmaaya.pk for KSE100, KMI30, KMIF, MIF, MBF, MGF, USDPKR
and GOLDPK, and from the free, keyless [fawazahmed0 currency-api](https://github.com/fawazahmed0/exchange-api)
daily snapshots for **GOLDINT (XAU/USD)**. (Investing.com, the original GOLDINT source, blocks automated
requests with HTTP 403.)

### Optional: import older history from CSV

The APIs only serve about a year. To load several years more (e.g. from the psx-trading-analysis project's
`data/prices` folder, with files named `<SYMBOL>.csv` and a `date,price` header):

```
cd backend/MarketAnalytics.Worker
dotnet run -- --import-csv D:\repos\psx-trading-analysis\data\prices
```

The import only adds dates that aren't already stored, so prices from the live sources always win, and it
exits when done. It is safe to run again.

## 5. Run the API and frontend

```
cd backend/MarketAnalytics.Api
dotnet run --urls http://localhost:5000
```

```
cd frontend
npm install
npm run dev
```

Open http://localhost:3000. The Vite dev server proxies `/api` to the API on port 5000.

## Start and stop everything (after setup)

Double-click **`start-app.cmd`** in the repo root. It starts PostgreSQL, builds the backend, starts the API, Worker
and website in the background, and opens http://localhost:3000. It keeps running after you close the window, and
anything already running is left alone. **`stop-app.cmd`** stops it all. Logs are in the `logs` folder.

It doesn't start automatically after a reboot, and .NET updates may close the API and Worker; run `start-app.cmd` again.
If prices are more than 4 days old, the Overview and instrument pages show a warning. `GET /api/health` reports whether
the database answers and the newest price date.

**News and sentiment switch:** `Features:News` in `backend/MarketAnalytics.Api/appsettings.json` turns news and sentiment
on or off (on since Nov 2026). Set it to `false` (or the environment variable `Features__News=false`) and restart for a
technical-only app: no News page, no news or combined signals, no news in summaries, alerts, holdings or the track record
(the combined signal is replaced by the technical one). The Worker collects news either way.

**Check for new data now:** a button on the Overview and Settings pages (`POST /api/data/refresh`) runs the same price,
payout and news update as the Worker (`MarketDataUpdater` and `NewsUpdater` in Infrastructure, shared by both) and says
what it found. One refresh runs at a time; a second request gets "already running".

**Independent checks** (`scripts/verify`, plain Python, no packages; the app must be running):
`python scripts/verify/verify_technical.py` recomputes every instrument's averages, RSI, MACD, Bollinger %B, votes, steady
score and trend from the price series without the app's code and lists any mismatch with the app (none in Nov 2026).
`python scripts/verify/verify_analytics.py` recomputes the headline figures (latest price, 1-day, 1-month and 1-year
change, 52-week high, funds' money in and out) straight from Sarmaaya and compares them with the app (none differ in
Nov 2026, apart from funds that paid out, where the app reinvests the payout by design).
`python scripts/verify/verify_news.py KSE100 GOLDPK` lists each instrument's direct stories of the last 7 days with their
scores, the news mood and the week's price change, to read by hand.

**Backups:** `start-app` backs up the database (prices, news, payouts) to the `backups` folder once a day and keeps the
newest 14; run `scripts/backup-db.ps1` for one now. Restore with
`pg_restore -h localhost -U postgres -d MarketAnalytics --clean backups/<file>.dump`.

## Tests

```
cd backend
dotnet test
```

Covers the indicator maths (Bollinger, EMA, RSI, MACD, SMA, weekly resampling) and the analytics service
(returns, drawdown, volatility, spike filter, signal scoring).

Website: `cd frontend`, then `npm run lint`, `npm test` (Vitest) and `npm run build`. GitHub Actions
(`.github/workflows/ci.yml`) runs the backend tests and these three on every push to `main` and every pull request.

## Pages

- **Dashboard (Market Overview)**: a plain-language market summary; price, 1D/1M/YTD/1Y change, RSI, 52-week range,
  Buy/Sell signal, long-term trend and 7-day news mood for every instrument; sortable columns; and what changed in the
  last 30 days, with optional browser notifications
- **News**: all collected news with sentiment, filterable by instrument, topic and mood
- **Guide**: plain-language explanation of every number, chart and signal (also available as ⓘ tooltips)
- **Instrument view**: price chart with SMA-20, Bollinger Bands and interval-specific moving averages
  (MA-4W for weekly, MA-6M / MA-12M for monthly). Indicators are computed on the full history before the
  timeframe is applied, so they cover the whole window; each line's latest value is shown in the legend.
  Also shows an "In plain words" summary, the Buy/Sell signal and its reasons, the long-term trend, all standard metrics, performance and risk stats with a
  plain reading of each, RSI / MACD panels, the news mood, the biggest moves with the news around them, and the
  latest news.
- **Comparison**: % change of several instruments on one chart, plus a performance table
- **Track Record**: how acting on the Buy/Sell signal and the long-term trend would have done against simply holding
- **Paper Trading**: a pretend Rs 1,000,000 that follows the steady signal, against the same money held in the KMI-30:
  value over time, what it holds, what it will trade next, every trade and why, and an adjustable trading cost
- **My Holdings**: what you own (units, optional price paid and date, saved only in the browser) with its value, gain,
  payouts received since buying, combined signal and trend, the stocks/gold/cash split, and a link that tests that split on
  the Portfolio page
- **Portfolio**: how mixes of stocks, gold and cash would have done, with your own mix (remembered in the browser)
  against preset mixes: return, worst fall, volatility, Sharpe, a growth chart and year-by-year returns
- **Settings**: default interval/timeframe (saved in the browser), suggested presets, and data source
  update status

## Market news

The Worker also collects news every hour (`NewsUpdateBackgroundService`) from:

- **Publisher RSS feeds**: Dawn Business, Business Recorder (latest news and markets), Express Tribune Business.
  Articles are tagged with topics (Pakistan stocks, Mutual funds, Interest rates & inflation, Rupee & dollar,
  Economy & IMF, Gold, Oil prices) by keyword rules in `NewsTopicClassifier`; Pakistan-specific topics require a
  Pakistan mention, so foreign stories ("European stocks fall") are not tagged.
- **Per-instrument Google News RSS searches** (`RssNewsFetcher.InstrumentSearches`), last 30 days. A result is
  linked to the instrument only if its title is about it (e.g. "PSX" is also Phillips 66's US ticker), and
  evergreen price pages ("Live Chart", "Constituents") are dropped.

The same story from several sources is stored once (matched on title). Feeds only carry recent items, so the
archive builds up from the first run (which backfills about 30 days).

**Direct vs background**: an article is *direct* for an instrument when its search found it or its main topic is
about it (gold news for gold, rupee news for USD/PKR). Wider topics (interest rates, IMF, oil) are shown as
*background* and are not counted in that instrument's news mood.
Each story is scored from each instrument's side: stocks with stocks (cheaper oil helps), gold with gold (a stronger
dollar hurts; for gold in Pakistan and the gold fund a weaker rupee helps, for world gold, priced in dollars, the
rupee doesn't count), USD/PKR opposite to the rupee. The News page's combined moods never average gold with shares
(Pakistan stocks, gold in Pakistan, gold worldwide, the dollar, stock funds, the gold fund, Shariah stocks): their
monthly moves are unrelated (KSE-100 and gold in Pakistan, 2020-2026: correlation 0.02), so an average would hide both.

**Sentiment** (`NewsSentimentAnalyzer`, rule-based, no AI) is read from the wording, from each instrument's point of view:

- A financial word list (gains, surges, reclaims, record high vs sheds, dives, rout, all-time low) and phrases read before
  single words ("snaps four-day rally", "pares gains" and "bulls head for the exit" are negative; "easing fears" and "ends
  losing streak" are positive; "up by Rs1,500" counts).
- Headlines are split into clauses and each clause's subject is found. Words count through how that subject affects the
  instrument: a stronger dollar is bad for gold and means USD/PKR rises, cheaper oil is good for Pakistani stocks and the
  rupee, the rupee gaining means USD/PKR falls, and silver or US tech stocks say nothing about gold.
- A headline whose own subject is unchanged, steady or stable is neutral.
- Strong words (surges, plunges) count 1.5x, mild ones (edges up, slight) half; the title counts double and its first
  clause double again; background clauses ("amid volatility") count half. One plain title word scores 80, mixed wording
  less. Confidence grows with the number of matching words and how much they agree. The matched words are shown.
- Stories about other countries' local markets (Indian rupee quotes such as "falls 9 paise to 94.50", Indian, Bangladeshi
  or Vietnamese gold rates) don't count unless the title clearly mentions Pakistan, and USD/PKR only counts currency stories.

Checked by hand in Nov 2026 against headlines labelled up, down or neutral (the old word list in brackets): on a sample
the rules were tuned on, 93% read correctly (79%); on a fresh sample, 80% before further fixes (75%); and on a third
sample never looked at before, 96% of 45 (76%). The old rules counted every foreign story, and 35% of the stories linked
to USD/PKR were about the Indian rupee; the filter now leaves out all but 1 of 13 in the last sample.

The per-instrument news mood is the confidence-weighted average over 7 days. Weighting recent news more was tested
(`scripts/research/news-and-ma-research.cs`): the faster the fade, the worse the news signal did (half-life 1 day: -2.7%
a year; 7 days equal: +7.8%; 14 days equal: +12.7%), and no weighting made the news mood predict the next 5 days
(correlation 0.00 to 0.05). News mostly reports moves already made, so the 7-day window is kept.

Retested in Nov 2026 with the improved sentiment (`scripts/research/news-forward-research.cs`; forward moves from the next
close, overlap-adjusted significance): the 7-day mood matches the past week's move clearly (KSE-100 r = +0.58, gold +0.35)
but not the next day (-0.05 to +0.04) or next 5 days (-0.05 to +0.05) on any instrument. For stocks and the gold fund there
is a weak, not significant link with the next 20 days (+0.12 to +0.15; +0.08 to +0.12 once the past week's price move is
taken out): after news Buy days KSE-100 rose +4.2% over 20 days against +2.0% after Sell days. Too weak to trade on.

Six other ways of reading the news were then tested (`scripts/research/news-strategies-research.cs`), with the ideas and
pass rules written down and committed before any result was seen, and the last 30% of the news period held back:
event news only (price reports left out), surprise against the 60-day average, news disagreeing with the price, contrarian,
story volume, and a 30-day window. On the first 70%, none passed: the strongest was |t| = 1.0 against a pass mark of 2
(e.g. 30-day mood vs stocks' next 20 days r = +0.17, t = +0.6). So nothing went on to the held-back period, which stays
unused for a future test. Conclusion: with this news (about 5,900 stories since 2021), no reading of it predicts prices;
news stays a description of what happened, and Buy/Sell decisions rest on the technical signals.

The State Bank's policy rate was tested next (`scripts/research/policy-rate-research.cs`, rules committed before the rate
history was fetched; rates in `scripts/research/data/sbp-policy-rate.csv` from the State Bank's published history).
Question: do stocks do better in the 6 months after a rate cut than after a rise? The first run found MIF's payouts
before 2020 missing, so they were added (below) and the development period rerun. On MIF 2005-2015, payouts included:
+11.8% after a cut against +6.8% after a rise, a difference of +4.9 points but t = 0.8 against a pass mark of 2. The
period holds only about 6 rate cycles, so one or two of them (the 2008 crash came while rates were rising) decide the
result. The "stocks after a cut, cash after a rise" rule earned +16.1% a year against +18.3% for holding, so it fails
too, though its worst fall was far smaller (-16% against -63%). 2016 onward stays unused for a future test.

**MIF payouts 2005-2017** (migration `AddEarlyMifPayouts`): the payout source lists MIF only from 2020, so its history
before then showed each payout as a fall. 2014-2017 use the amounts Al Meezan published; 2005-2013 aren't published
anywhere reachable, so they are the one-day NAV drop on each July ex-date (several are exact round amounts, such as
Rs 17.50 and Rs 10.00), which also carries that day's market move. No payout in FY2009, FY2018 or FY2019. Effect:
MIF 2005-2019 went from -0.7% a year (price only) to +13.6% a year (with payouts); since 2005, from +4.3% to +15.5%.

**How much to hold in stocks** (`scripts/research/risk-rules-research.cs`, rules committed before running; MIF with
payouts, cash at the policy rate minus 1%, 0.5% per trade; development to 2015, holdout 2016 on; pass = worst fall at
least 25% smaller than holding's and yearly return no more than 2 points lower):
- Cut stocks when markets turn jumpy (volatility targeting): failed. 2006-2015 +10.3% a year against +14.4% holding.
- **Stronger than cash** (hold stocks only while their last 12 months beat cash; checked monthly): **passed both
  periods**, the first rule in this project to do so. 2006-2015: +12.8% a year, worst fall -25%, against +14.4% and
  -63% for holding. 2016-2026: +15.6% a year, worst fall -23%, against +12.7% and -57%. About one switch a year.
- Robustness, checked after the result: 6-, 9- and 12-month lookbacks all cut MIF's worst fall to -25%..-41% with
  similar returns; on KSE-100 and KMI30 since 2021 (no big crash) it matched holding. Caveats: about 4 big falls in
  21 years decide the result, and cash in Pakistan paid unusually well (up to 21%), which helps the rule.

**Trading volume and fund flows** (`scripts/research/volume-research.cs`, committed before running on Nov 14 2026;
KMI-30 price and volume decide, MIF with payouts is held, cash and costs as above; development Mar 2014 to 2019,
holdout 2020 on; fund flows: development 2010-2017, holdout 2018 on). Volume is "confirming" when the 20-day average is
at least the 100-day average.
- Volume confirmation for entries: failed for the golden cross and stronger than cash (no help, slightly worse).
  **Passed both periods for the technical signal** against its own price-only version: development +8.9% a year and
  worst fall -15% against +5.1% and -28%; holdout +9.7% and -24% against +6.3% and -49%. It halves the moves too.
  But it still trails simply holding MIF (holdout +19.8%) and stronger than cash (+19.4%, worst fall -23%), and the
  same test with KSE-100 deciding (information only) failed its holdout. Volume makes a weak rule less bad; it does
  not make one worth following.
- On-balance volume: failed badly (-7.7% a year in development, 160 moves). Selling climaxes (2% falls on twice the
  usual volume): only one per period, too rare to use. Contrarian fund flows (buy after money leaves MIF): failed
  (development -4.3 points, the opposite of the idea; holdout +1.8).
- Volume history (Sarmaaya `indices/volume-history`) starts Nov 2013; fund sizes (`mutual-funds/aum-history`) are
  monthly and were in thousands of rupees before 2025.
- The "How busy trading is" chart shows the last six months of daily volume, each bar green when the price closed up
  that day and red when it closed down (prices read through `PriceHistory`). It is for reading the market only: the
  on-balance volume test above is the same idea as a rule, and it failed.

**Longer price history** (`scripts/research/backfill-history.cs`, Nov 14 2026): most instruments had been added with
prices from 2020 or later although the source goes back much further. Added after checking the source matches the
stored prices (99.7-100% of overlapping days): KSE-100 from 2002, KMI-30 from 2009, MBF from 2005, KMIF from 2012,
MGF from 2015, USD/PKR from 2010, plus missing days of MIF (2008-09) and MGF (2024). Gold (Pakistan) before 2019 is
monthly at the source and was left out. Earlier results that used KSE-100, KMI-30 or MGF "since 2020/2021" can now be
rechecked on the longer history (as new tests, since those periods were already seen).

**Biggest moves**: for each of an instrument's largest daily moves in the last 30 days, the API returns the news
published from the day before to the next trading day (so weekend reports of a Friday move are included).

## Signals and metrics

**Buy/Sell signal** (`MarketAnalyticsService`, rules in `SignalRules`), computed from daily prices. Each rule adds +1
(bullish), -1 (bearish) or 0:

| Rule | +1 | -1 |
| --- | --- | --- |
| Price vs 200-day average | price above 200-period SMA | below |
| Price vs 50-day average | price above 50-period SMA | below |
| Momentum | MACD above its signal line | below |
| RSI (14) | below 30 (oversold) | above 70 (overbought) |
| Bollinger Bands | below the lower band | above the upper band |

Score >= 3 Strong Buy, 1 to 2 Buy, 0 Hold, -1 to -2 Sell, <= -3 Strong Sell. Rules without enough history are skipped.

**News signal**: the confidence-weighted average sentiment of direct news over the last 7 days (the news mood), from
-100 to +100. +20 Buy, +60 Strong Buy, -20 Sell, -60 Strong Sell; with fewer than 3 articles, Hold.

**Combined signal**: Buy or Sell only when technical and news clearly point the same way (each at least +20, or each at
most -20), scored as their average; otherwise Hold, which keeps any existing position. Rules live in `SignalRules`, shared
by the live signals and the backtest. All three signals display on the same -100 to +100 scale.

**Steady technical signal** (the default): the daily vote score averaged over the last 20 trading days
(`SignalRules.SteadyScores`), -100 to +100 with the same Buy/Sell thresholds. The daily score flips often and trading
costs eat its gains; in testing the 20-day average earned about +17% a year with 2 trades against +7% with 19 trades
(holding about +20%). A switch at the top of the Overview, instrument, Track Record and My Holdings pages chooses steady or
daily (remembered in the browser); the combined signal (`steadyCombinedSignal`), alerts (`/api/alerts?technical=`) and
track record (`steadySignal`, `steadyTechnical`, `steadyCombined` rules) follow it. The instrument page still lists
today's five votes.

**Long-term trend**, shown beside them: Up while the 50-period average is above the 200-period average (golden cross),
otherwise Down, with the date it last changed. The averages cross weeks after a turn, so it also shows a phase:
**recovering** when the trend is Down but the price is back above both averages, **weakening** when it is Up but the
price is below both.

**Shared news:** instruments linked to the same stories (all Pakistani stock news counts for KSE-100 and KMI-30, the
Meezan stock funds share their searches, and both gold prices share gold news) get identical news signals. The API lists
them in `newsSignal.sharedWith`, and the pages say they are one reading, not separate ones.

**All metrics** (`TechnicalMetrics`), on each instrument's page: SMA and EMA (10, 20, 50, 100, 200); RSI, Stochastic RSI,
Stochastic %K/%D, Williams %R, CCI, MACD, PPO, rate of change, momentum, TRIX; Bollinger bands, %B and bandwidth, Donchian
channels, 20-period volatility; CAGR (1, 3, 5, 10 years), volatility, max drawdown, Sharpe, Sortino, Calmar, Value at Risk,
best and worst period, share of periods up, and beta, correlation and alpha against the KSE-100. Sharpe, Sortino and alpha
assume cash earns 10% a year.

Sources provide only one closing price per day, so ATR, ADX, Parabolic SAR, Ichimoku (need highs and lows) and OBV, VWAP,
MFI (need volume) are not available, and Stochastic, Williams %R, CCI and Donchian use closes instead of highs and lows.

One-day price spikes that immediately reverse (data errors in the sources) are filtered out when prices are read.
### Fund payouts (dividends)

A fund's NAV drops by about the payout on the day it pays one. The Worker stores each Meezan fund's payouts from
`https://beta-restapi.sarmaaya.pk/api/mutual-funds/payouts/{fundId}` (same fund id as its NAV URL) after each daily
price update, in the `FundPayouts` table. Prices are adjusted when read (`PayoutAdjuster`), stored NAVs are untouched:

- The source's payout date can be a few days before the NAV drop, so each payout is matched to the day within 5 days
  whose fall is closest to the payout amount, preferring earlier days.
- Prices before each payout are scaled by (1 - payout / NAV before it), like adjusted stock prices. The latest price
  stays the real NAV, and returns, metrics, charts and backtests count payouts as reinvested.
- The fund page lists the payouts and the last 12 months' payouts as a share of the price.
- Gaps filled by migrations: the source lists MIF's payouts only from 2020 and MCF's only from 2018.
  `AddEarlyMifPayouts` adds MIF 2005-2017 (2014-2017 as published by Al Meezan; 2005-2013 are the July ex-date NAV
  drops, which include that day's market move). `AddEarlyMcfPayouts` adds MCF 2010-2017 from its NAV drops, which
  are exact for a cash fund except where a drop spans a gap in the price data. KSE-100 and KMI-30 are price indices
  and exclude stock dividends.

## Track record (backtest)

Older news for this test comes from a one-off, slow download (safe to re-run, stops if refused):

```
cd backend/MarketAnalytics.Worker
dotnet run -- --backfill-news 2021-05-01
```


`BacktestService` replays the signal over stored daily prices, using the same rules as the live signal
(`SignalRules`). Strategy: invested after a positive score, in cash after a negative one, unchanged on zero.

- No look-ahead: indicators use only prices up to their own day, and trades happen at the next day's close.
- Costs: each trade pays `costPercent` (default 0.5%, adjustable on the page). Holding pays one purchase.
- Testing starts once all five rules can be evaluated (200 periods), and needs at least 250 further days.
- Verdict: **Helped** (at least the return of holding), **LowerRisk** (less return, but worst fall at least a third
  smaller and more return per unit of fall), otherwise **DidNotHelp**. Under 3 years is flagged as too short to judge.
- Limits: fund prices count payouts but index prices exclude dividends, cash earns nothing in the main result (a 10% a year variant is also shown), and
  the history is mostly a rising market.

Result on the data as of Nov 2026, at 0.5% per trade: no instrument beat holding, GOLDPK lowered risk at a lower
return, and the other 8 did worse. With no costs, 4 of 9 came out slightly ahead, so frequent trading is a large part
of the shortfall. The rules were deliberately not tuned to improve this, since that would only fit them to the past.

Two slower rules, fixed before seeing their results, are tested the same way: **golden cross** (invested while the
50-period average is above the 200-period) and **monthly trend check** (on the first trading day of each month,
invested if the price is above its 200-period average). At 0.5% per trade both beat the current signal on 8 of 9
instruments by trading far less, but mostly matched or trailed holding (KSE-100: golden cross +26.8% a year against
+26.6% holding and +13.4% for the signal). They make few trades, so this is weak evidence. Golden cross is shown as the long-term trend beside
the signal; it was picked after seeing this test, so its figures may flatter it.

### Which rule does best

`scripts/research/signal-research.cs` compares every rule with holding: costs of 0%, 0.5% and 1%, cash at 0% or 10%, first
half against second half, picking rules each quarter with no hindsight, and a luck check by reshuffling blocks of days.
Results on the 6 instruments with at least 3 years of news (Nov 2026, 0.5% per trade, cash earning nothing):

| Rule | Return per year | Worst fall | Sharpe | Trades per year |
| --- | --- | --- | --- | --- |
| Holding | +22.6% | -25.6% | 1.01 | 0 |
| Golden cross | +19.9% | -22.6% | 1.03 | 1.5 |
| Monthly trend check | +18.3% | -23.7% | 0.98 | 1.9 |
| Both agree (the combined signal) | +16.2% | -17.7% | 0.99 | 6.2 |
| Balanced average of technical and news | +10.5% | -33.7% | 0.64 | 12.6 |
| Technical | +8.3% | -33.8% | 0.51 | 19.4 |
| News | +7.8% | -21.7% | 0.55 | 18.1 |
| Simple average of technical and news (old combined) | +7.4% | -33.1% | 0.47 | 18.4 |

Holding did best on return. No rule beat it reliably, and choosing rules quarter by quarter did worse
(+25.6% against +28.4% over the same period). Technical, news and the simple average trailed by more than luck explains. With cash at an assumed
10% a year, golden cross roughly matches holding (+22.9% against +22.6%). Both agree had the smallest falls. It and the
choice of golden cross were picked after earlier tests on this data. Older news is a sample of a few stories per week,
sentiment is read from headline wording, index dividends are excluded, and the history is mostly a rising market.
Fund figures count payouts (added Nov 2026; holding rose from +21.8% to +22.6%, partly from newer prices too). News and
combined figures use the corrected sentiment (Nov 2026; before it: news +5.1%, both agree +15.4%).

**Moving averages** (`scripts/research/news-and-ma-research.cs`, full history, 0.5% per trade, holding +19.5% a year):
the 5-vote technical signal earned +6.8% with 18.6 trades a year. Averaging its score over the last 20 days earned +16.7%
with 1.8 trades; the golden cross +17.2% and price above both its 50- and 200-day averages +17.4%, each with a smaller
worst fall than holding (-29% against -34%) but behind it in both halves of the history. Faster averages (price vs 50-day,
EMA 12/26) did little better than the plain signal. In the combined signal, a technical score averaged over 5 to 20
days earned +18.8% to +19.2% against +16.2% (holding +22.6%), with 1.4 to 3.1 trades a year instead of 6.2.

## Stronger than cash, and the forward record

**Stronger than cash** (`StrongerThanCash`): on the first trading day of each month, compare an instrument's 12-month
return (payouts included) with the Meezan Cash Fund's over the same 12 months. The rule stays invested while it is
ahead and waits in cash while it is behind. It is the one rule that passed a test fixed in advance on both periods
(see the research notes above). The analytics include it as `strongerThanCash` for stock and gold instruments (not
cash and income funds or USD/PKR); the instrument page, the Overview's glance cards, Track Record and the Guide show
it. With MCF's payouts filled in, the app's version gives the same answer as the research version (policy rate minus
1%) in 193 of 197 months since 2010; MCF earned about 1.1 points a year less than that assumption.

**Forward record** (`SignalSnapshots` table, `SignalRecorder`, `GET /api/signal-record`): after every price update
(the Worker's, and the refresh button's) the app saves each instrument's daily, steady, news and combined signals,
trend and stronger-than-cash answer for its latest price date. A reading is updated until the next price arrives and
never written for an older date, so nothing is recorded with hindsight. Track Record's "Live record" scores the saved
readings by the move over the next 20 trading days from the next close, grouped by what the app said. Started
9 Nov 2026; results appear after about a month and mean something after about a year.

## Paper trading

`PaperTrader` (tables `PaperAccounts`, `PaperHoldings`, `PaperOrders`, `PaperTrades`, `PaperDays`;
`GET /api/paper-trading`, `PUT /api/paper-trading/fee`) keeps a pretend account that acts on the steady signal for the
ten Shariah stocks. It runs after every price update, like the forward record, and opens by itself on the first update
after installation. The rules, the reasons for them and the known limits are in
[`docs/plans/paper-trading.md`](docs/plans/paper-trading.md); they were fixed before the account started.

- A day is recorded once, from final prices (after 6 pm Pakistan time), and never changed. If the app was off, the
  missed days are worked out in order, each from prices up to that day.
- There is no restart button on purpose: restarting after a bad spell would flatter the record.
- No real orders. A real broker would be another `ITradeBroker`; no public PSX broker API was found (December 2026).

## Shariah stocks and the Rankings page

**Ranking** (`scripts/research/stock-rankings.cs`, criteria committed before running, Nov 14 2026): the 291
Shariah-compliant companies in the KMI All-Share index (Sarmaaya `indices/sunbrust/KMIALLSHR`), prices from Sarmaaya
`stocks/price-history` (back to 2002). Eligible: 5+ years of prices and a median of Rs 10 million+ traded a day over the
last year (83 companies). Score: equal-weight percentile ranks of (a) yearly growth minus the KSE-100's over the same
dates, (b) share of calendar years ahead of the KSE-100, (c) yearly growth divided by the worst fall. Top 5 per
industry; best industry = highest median score (3+ ranked companies); final 10 = highest scores, at most 2 per
industry. Prices only (dividends are listed only from about 2022), like the KSE-100 itself.
- Two corrections after running, labelled in the script header: the first split rule erased real crashes (penny
  shares, the 2008 freeze); the second caught the source's multi-day price glitches. The final rule is
  `StockSplitAdjuster` (below). Each final-10 company's adjustments were checked by hand against known splits and
  bonus issues.
- Result: **GHNI, SYS, SAZEW, SRVI, PIOC, JVDC, MARI, FATIMA, MEBL, DCR**; best industry Automobile Assembler. PIOC
  and GHNI start in 2002 as distressed penny shares, which drives much of their record. Survivorship: today's
  Shariah list leaves out failed companies. The page says these are past records, not picks.
- Output `frontend/public/data/stock-rankings.json`, shown on the **Rankings** page. Rerun the script to refresh it.

**Tracked stocks** (`TrackedStocks`, Application): the one list the seed (`InstrumentType.Stock`, ids 14-23,
migration `AddShariahStocks`), news searches (Google News by company name) and news topics (company-name patterns)
read. Changing the selection = edit the list + a migration.
- **Splits and bonus issues** (`StockSplitAdjuster`): Sarmaaya gives share prices as traded, so a 5-for-1 split looks
  like -80%. A move below -15% or above +18% (beyond PSX's daily limits) counts as one when the trading days are at
  most 7 days apart, the price was at least Rs 20, and the price is steady (within 10% of the middle) for the 5 days
  before and after, or no other such move is among them and it is
  a fall of more than 10% for each weekday it took (a split during a fast rise or fall); one-day spikes are removed first. For stocks the updater always fetches the full history and
  stores it adjusted, so a new split rescales everything once. Funds, indices, gold and the dollar are untouched.
  A new jump is held back until five prices exist from it on, so the share's page stands still for four trading days
  after a split; before that, a split and a few days of wrong prices look the same.
- **An index's last stored day is read again** at each update, in case it was first read before the market closed.
- Volume comes from the same price history. The overview shows them as a "Shariah stocks" group.
- Company data pages ("SYS Technical Analysis - Systems Ltd") are excluded from news collection.

## Market brief (the only AI)

The Brief page writes one page in plain words, on request: Pakistan stocks, gold, the rupee, cash and interest
rates, the world economy, what history says about the coming months and the next year, and what to watch.
- **Facts come from the app** (`DailyBriefService.BuildFactsAsync`): every instrument's analytics (changes, trend,
  signals, stronger than cash, volume, fund flows), the last 7 days' headlines, the research findings, and
  `HistoricalOutlook`: for KSE-100, MIF, MGF and USD/PKR, what followed earlier days in the same trend state (Up,
  Up but weakening, Down, Down but recovering) over 1 month, 6 months and 1 year: share higher, middle, 10th and
  90th percentile, number of separate spells, against all days. The facts are saved with each brief.
- **Writing** (`ClaudeCodeBriefWriter`): runs `claude -p` (Claude Code, installed and signed in on this computer) in
  an empty temp folder with only WebSearch/WebFetch, no project settings, MCP servers or saved session. It uses the
  user's Claude plan (Pro), so no API key and no extra charge; it counts towards the plan's usage limits. About 1-3
  minutes. `Brief:ClaudePath` in the Api settings can point at claude.exe if it isn't on the PATH.
- The system prompt: only figures from the facts or cited pages; the future only as historical base rates and
  scenarios; no buy/sell instructions; plain words; fixed sections; sources listed at the end (shown as links).
- API: `GET /api/brief/latest` (latest brief, and whether Claude Code is available), `POST /api/brief` (write one).
  Briefs are kept in the `DailyBriefs` table.

**The brief without the PC: skill and morning routine.**
- Skill `.claude/skills/pakistan-market-brief/`: `scripts/facts.py` gathers the same facts from Sarmaaya and Google
  News without the database (standard-library Python; KMI-30 stands in for MIF in the history-based outlook, since
  MIF's 2005-2013 payouts are estimated in the app's database only); `references/writing-rules.md` is the app's
  writing instructions, kept identical by `CloudBriefTests`. Test cases with graders in `evals/`. Usable in Claude
  Code here and, packaged, in the Claude app.
- Cloud routine "Morning market brief (Pakistan)" (`trig_01LvU3hwaC9wUAK8veBv5iWq`, claude.ai/code/routines): weekdays
  8:30 am Pakistan time (03:30 UTC), after the PSX and US closes and an hour before the PSX opens. It runs the skill,
  saves the brief as a Claude document and sends a phone notification; no email. Its environment ("Default") must
  allow beta-restapi.sarmaaya.pk and news.google.com (Network access, Limited). It checks out `feature/volumes`
  until that branch is merged.

## Alerts (what changed)

`AlertService` (`GET /api/alerts?days=30`) recomputes each day's technical, news and combined signal and trend direction
from that day's close (`SignalHistory`, the same code as the backtests) and lists the days one changed side (Buy, Hold,
Sell; Buy to Strong Buy doesn't count). Important changes are the combined signal turning Buy or Sell and the trend
turning; Hold means stay as you are, so a move to Hold isn't one. The Overview lists important changes (all on request)
and can notify in the browser while the app is open, checking every 30 minutes. Nothing is stored, so the list always
matches the current rules and data.

## Portfolio mix

`PortfolioService` (`GET /api/portfolio` for the presets, `POST /api/portfolio` with up to 12 mixes) replays mixes of
instruments over payout-adjusted prices. **Meezan Cash Fund (MCF)** was added as the cash instrument (its payouts are
listed from 2018, its prices go back to 2009); it is marked as cash, so it shows no Buy/Sell signals and is left out of the
signal backtests and the market summary counts.

Low-risk funds are marked on the instrument itself (`Instruments.LowRiskKind`: "Cash fund" or "Income fund"), so
adding one is a database entry. Three more low-risk Meezan funds are tracked the same way (no signals, no trading cost in mixes): **MRAF** (Meezan Rozana
Amdani Fund, a cash fund whose price stays at Rs 50 and which pays its return out daily, 2,500+ payouts since 2019, so its
return comes entirely from the payout adjustment), **MIIF** (Meezan Islamic Income Fund; prices from 2007, payouts listed
from 2018, so earlier falls are unadjusted payouts) and **MMP-I** (Meezan Daily Income Fund, Meezan Munafa Plan I, from
Aug 2023). Payouts are matched to price days by binary search, since daily payouts made a full scan slow.

- All mixes in one comparison use the same dates, from when every chosen instrument has prices.
- Rebalancing at the first close of each year, half-year or quarter, or never. The optional trend filter keeps each risky
  part in cash while its own golden cross is down, acting at the close after the trend turns.
- Each buy or sell pays the chosen cost, except moves into and out of the cash fund. Money not in the mix earns what MCF
  earned.
- The 9 preset mixes were fixed before seeing their results.

Result (Aug 2020 to Nov 2026, 0.5% per trade, cash fund +12.4% a year):

| Mix | Return per year | Worst fall | Sharpe |
| --- | --- | --- | --- |
| All in stocks (MIF) | +22.4% | -23.5% | 0.47 |
| Stocks 50, gold 50 | +21.1% | -19.2% | 0.60 |
| Stocks 60, gold 20, cash 20 | +20.3% | -13.1% | 0.60 |
| Stocks 40, gold 30, cash 30 | +18.9% | -11.2% | 0.63 |
| Stocks 20, gold 20, cash 60 | +16.2% | -4.8% | 0.64 |
| All in gold (MGF) | +18.6% | -25.9% | 0.31 |
| All in cash (MCF) | +12.4% | 0% | - |
| All in stocks, trend filter | +20.3% | -27.2% | 0.43 |
| Stocks 60, gold 20, cash 20, trend filter | +18.2% | -16.5% | 0.51 |

Mixing gave up a little return for much smaller falls: 60/20/20 kept 20.3% of the 22.4% a year and cut the worst fall
from -24% to -13%, a better trade-off than any Buy/Sell rule. The trend filter hurt here. Only about 6 years can be
compared (the gold fund starts in Aug 2020), mostly a rising market.

## Nice to have

- **Alerts outside the browser**: email or phone notifications (needs a mail or push service)

- **Validation**: FluentValidation for API request models
- **Testing**: API integration tests, frontend component tests
- **Logging**: structured logging (Serilog)
