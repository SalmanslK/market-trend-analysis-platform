# Fund payouts — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** prices and charts

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Fund payouts*, and `PayoutAdjuster`, `FundPayoutFetcher`:

- stores each Meezan fund's payouts and counts them as reinvested in every return.

## 2. The decision this rests on

Stored prices stay as published; the adjustment happens on reading. MIF's 2005-2013 payouts are estimates from the price drop, because they are not published anywhere reachable.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Fetch and store payouts | — | BE | Built | — | — | — |
| 2 | Adjust prices when they are read | — | BE | Built | — | — | — |
| 3 | Earlier MIF and MCF payouts added by migration | — | BE | Built | — | — | — |
