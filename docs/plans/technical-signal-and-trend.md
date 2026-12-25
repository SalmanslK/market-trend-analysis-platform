# Technical signal and long-term trend — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** prices and charts

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Signals and metrics*, and `SignalRules`, `TechnicalMetrics`:

- scores five fixed rules into Buy, Hold or Sell, averaged over 20 days by default;
- shows the long-term trend from the 50- and 200-day averages, and all standard metrics.

## 2. The decision this rests on

The rules live once, in `SignalRules`, shared by the live signals and the backtests. They were deliberately not tuned after the backtest, which would only fit them to the past.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | The five-rule score | — | BE | Built | — | — | — |
| 2 | Steady (20-day average) and daily modes, with a switch | — | BE | Built | — | — | — |
| 3 | Long-term trend with its recovering and weakening phases | — | BE | Built | — | — | — |
| 4 | All standard metrics | — | BE | Built | — | — | — |
