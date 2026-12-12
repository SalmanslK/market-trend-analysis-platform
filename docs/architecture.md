# Market Analytics — architecture

How we build, and **why** each rule exists. The rules themselves are in the `CLAUDE.md` files; this
guide is the reasoning behind them. Each section below is linked from an instruction file.

## 1. Overview

A .NET 10 back end in five projects under `backend/`, a React front end under `frontend/`, and PostgreSQL. Each
project may depend only on the ones before it:

| Project | Holds | Depends on |
|---|---|---|
| `MarketAnalytics.Domain` | Entities, enums, value objects | nothing |
| `MarketAnalytics.Application` | Services, DTOs, the signal and price rules, repository and service interfaces | Domain |
| `MarketAnalytics.Infrastructure` | EF Core and PostgreSQL, migrations, repositories, data fetchers, news, the brief writer, `Updates/` | Domain, Application |
| `MarketAnalytics.Api` | Controllers, the answer cache, start-up and migration | Application, Infrastructure |
| `MarketAnalytics.Worker` | The scheduled price and news updates, CSV import, news backfill | Application, Infrastructure |
| `MarketAnalytics.Tests` | xUnit tests | Application, Infrastructure, Worker |

The front end talks to the API only, through `/api` (Vite proxies it to port 5000 in development). The API and the
Worker share one database and one update path: `Infrastructure/Updates/` (`MarketDataUpdater`, `SignalRecorder`)
runs from the Worker's schedule and from the API's "Check for new data" button, so both write the same way.

The API reaches `ApplicationDbContext` directly in two places only: `DataCache` reads the newest update-log and news
ids as the data's version, and `/api/health` reads the newest price date. Everything else goes through a
repository interface from Application.

## 2. Where classes live

- **Entities** in `Domain/Entities`; their EF mapping in `Infrastructure/Data/Configurations/<Entity>Configuration.cs`.
- **A calculation every part of the app must agree on** is a static class in `Application/Services`
  (`PriceHistory`, `PriceDataCleaner`, `PayoutAdjuster`, `SignalRules`, `SignalHistory`, `StrongerThanCash`,
  `TrackedStocks`, `StockSplitAdjuster`, `HistoricalOutlook`). *Why:* the live app, the backtests, the alerts and
  the research scripts must give the same answer, so there is one copy of each rule
  ([`CLAUDE.md`](../CLAUDE.md), *Shared code paths*).
- **A service with dependencies** is an interface in `Application/Interfaces/Services` and a class in
  `Application/Services`, registered in `Api/Program.cs` (and `Worker/Program.cs` when the Worker needs it).
- **Anything that touches the outside** — the database, HTTP, the file system, a process — is in Infrastructure,
  behind an Application interface where Application calls it (`IEconomyProvider`, `IBriefWriter`, the repositories).
- **DTOs** in `Application/DTOs`, one file per area.
- **Front end:** one file per page in `src/pages/`; API clients, types and all plain-language text in
  `src/services/` (`plainLanguage.ts`, `answers.ts`, `glossary.ts`).

## 3. Database

PostgreSQL through EF Core and Npgsql. Migrations live in `Infrastructure/Migrations` and are applied by the API
when it starts (`Database.Migrate()`); only the API migrates, and `start-app` starts the Worker after the API is
ready. *Why:* pulling new code never needs a manual `dotnet ef database update`. Hand-written data migrations
(fund payouts entered by hand, instrument changes) carry `[DbContext]` and `[Migration]` attributes and keep their
ids in time order. The schema stores raw data — prices, volumes, payouts, news, briefs, the update log and the
Live record — and computes indicators on demand. The connection string lives in the API's user secrets
([`SETUP_CHECKLIST.md`](../SETUP_CHECKLIST.md), section 1).

## 4. Request handling (no CQRS)

There is no CQRS, mediator or dispatcher: a controller calls an application service directly, and the service
calls repositories. Expensive answers (analytics, alerts, backtests) go through `DataCache`, which keeps a result
until new prices or news arrive (the newest update-log and news ids are its version) or 30 minutes pass;
`CacheWarmer` recomputes them in the background.

## 5. Auditing

There is no audit trail of user actions: there is one user and no logins. `DataUpdateLogs` records every price
update per instrument (records fetched, status, error), which the Settings page shows and `DataCache` uses as the
data's version.

## 6. Errors and results

- Unhandled errors return a short JSON problem description (`AddProblemDetails`, `UseExceptionHandler`), never a
  stack trace.
- A controller answers a bad request with `BadRequest("<plain sentence>")` and a missing thing with `NotFound()`;
  there is no result type.
- An update failure for one instrument is caught, logged and written to `DataUpdateLogs` as Failed; the others carry
  on, and a recording failure never stops the Worker (`SafetyNetTests`).
- An optional outside source that is down falls back to a saved copy (`EconomyProvider`) or is simply left out.

## 7. Cross-cutting decisions

- **No look-ahead.** A decision made at a day's close acts from the next day; forward moves start at the next close.
  *Why:* backtests that peek at the same day's close look better than any real investor could do.
- **The Live record is append-only in time** (`SignalRecorder`). *Why:* it exists to judge the signals without
  hindsight.
- **Research is pre-registered** — hypothesis and pass mark committed before the run, held-back periods looked at
  once ([`CLAUDE.md`](../CLAUDE.md), *Research discipline*).
- **News is optional** (`Features:News`); with it off the app is technical only.
- **The brief is the only AI.** It runs `claude -p` on the user's Claude plan in an empty folder, with a prompt that
  forbids invented numbers and forecasts beyond the app's historical base rates. *Why:* no API key, no extra charge
  ([`TRACKER.md`](../TRACKER.md), *Decided not to do*).

### External side effects (email and HTTP)

The app sends no email and posts to no outside system. Outbound HTTP is read-only fetching: each fetcher is a typed
`HttpClient` registered in `Program.cs` (Sarmaaya, the currency API, RSS feeds, the World Bank). The one outside
process is the brief writer's `claude -p`, run only on request.

### LINQ method syntax and correlated subqueries

Queries use LINQ method syntax only. Repositories load an instrument's whole ordered series (`AsNoTracking` for
reads) and the calculations run in memory over it; there are no correlated subqueries or raw SQL outside
migrations.

### When to take a library, and when not to

The back end takes few packages (EF Core, Npgsql, HtmlAgilityPack) and the front end few (React, React Router,
Recharts, axios). The independent checks in `scripts/verify/` are plain Python with no packages, so they share
nothing with the app's code; the research scripts are single-file C# run with `dotnet run x.cs`.
[`SETUP_CHECKLIST.md`](../SETUP_CHECKLIST.md), *Nice to have*, lists libraries considered and not yet taken.

## 8. Testing

Back-end tests are xUnit in `backend/MarketAnalytics.Tests`; front-end tests are Vitest beside the code in
`frontend/src/services/`. Plain-language helpers get Vitest tests. Tests that need a database use EF Core's
in-memory provider. How to run them: [`tests/CLAUDE.md`](../tests/CLAUDE.md). The calculations are also checked
against the source by the independent scripts in `scripts/verify/`.

## 9. Adding a new feature

1. Read the feature's section in [`SETUP_CHECKLIST.md`](../SETUP_CHECKLIST.md) and write its plan in
   [`plans/`](plans/).
2. Domain entity → its configuration → a migration (`dotnet ef migrations add Name -p MarketAnalytics.Infrastructure
   -s MarketAnalytics.Api`, from `backend/`).
3. Repository interface in Application and its class in Infrastructure; the service; the controller; register them
   in `Program.cs`.
4. Prices through `PriceHistory.LoadDailyAsync`, signals through `SignalRules` / `SignalHistory`; never a new copy.
5. The front end: an API client in `src/services/api/`, the page, plain-language text, and an ⓘ tip in `glossary.ts`
   for every new number or term; it must work at 390 px.
6. Tests; then update `SETUP_CHECKLIST.md` and `TRACKER.md`.

## 10. Naming

- `<Thing>Service` / `I<Thing>Service`, `<Entity>Repository` / `I<Entity>Repository`, `<Entity>Configuration`,
  `<Source>Fetcher` / `<Source>DataFetcher`, `<Area>Dtos.cs`, `<Area>Controller`.
- Static rule classes are named for the rule (`SignalRules`, `StrongerThanCash`, `PayoutAdjuster`).
- Front end: `<area>Api.ts` for API clients, `<Page>.tsx` for pages, `<name>.test.ts` beside the file it tests.
- Words on screen follow [`system-overview.md`](system-overview.md), *Vocabulary*.

## 11. What not to build

- Anything that trades, gives advice or presents a signal as a prediction.
- Logins, roles or multi-user features: the app runs for one person on their own computer.
- The ideas already tried or rejected: [`TRACKER.md`](../TRACKER.md), *Decided not to do*.

## Known trade-offs

- **Closing prices only.** The sources give closing prices, so no indicator that needs highs and lows (ATR, ADX).
- **Payouts reinvested.** Fund returns include payouts, so they differ from the source's raw price change by design;
  MIF's 2005–2013 payouts are estimates.
- **Computed on demand, cached in memory.** Indicators, alerts and backtests are recomputed from raw prices and kept
  only in the API's memory cache, so they always match the current rules and data, at the cost of recomputing
  them after every update (`CacheWarmer` does it in the background).
- **No holiday calendar.** The "prices are old" warning (over 4 days) can raise a harmless false alarm after a long
  weekend.
- **The API migrates at start-up.** Convenient for one machine; there is no separate migration step.
- **Ten stocks, not all of the KMI-30.** All KMI-30 companies are ranked on the Rankings page, but only ten are
  followed as instruments, to keep the app's size and load down.
