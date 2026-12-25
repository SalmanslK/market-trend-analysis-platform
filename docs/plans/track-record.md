# Track Record (backtests) — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** technical signal and trend, news, fund payouts

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Track record*, and `BacktestService`:

- shows what acting on the signals or the trend would have earned against simply holding.

## 2. The decision this rests on

No look-ahead: a decision at one day's close trades at the next day's close. The result is shown even though most rules did worse than holding.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Replay the signal over stored prices | — | BE | Built | — | — | — |
| 2 | Golden cross and monthly trend check, tested the same way | — | BE | Built | — | — | — |
| 3 | Trading costs, and a verdict that says when the history is too short | — | BE | Built | — | — | — |
