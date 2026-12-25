# Prices, charts and indicators — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** nothing

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md) and `Infrastructure/DataFetchers`, `Updates/MarketDataUpdater.cs`:

- fetches daily prices for the indices, Meezan funds, gold and USD/PKR every 6 hours, or on request;
- shows them as charts with moving averages, Bollinger Bands, RSI and MACD, and compares instruments.

## 2. The decision this rests on

Every calculation reads prices through `PriceHistory`, or takes the same steps itself (`MarketAnalyticsService`: `RemoveSpikes`, then `PayoutAdjuster`), so the app, the backtests and the alerts agree. A change to those steps is made in both. Indicators use the full history, then the window is applied.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Fetch and store daily prices, only what is new | — | BE | Built | — | — | — |
| 2 | Import older prices from CSV; the live sources always win | — | BE | Built | — | — | — |
| 3 | Older history added where the source has it | — | BE | Built | — | — | — |
| 4 | Charts, indicators and the Comparison page | — | BE | Built | — | — | — |
| 5 | "Check for new data" button, sharing the Worker's update | — | BE | Built | — | — | — |
