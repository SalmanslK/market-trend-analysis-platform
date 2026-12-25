# Shariah stocks and Rankings — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** prices and charts, signal research

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Shariah stocks and the Rankings page*, and `TrackedStocks`, `StockSplitAdjuster`:

- follows ten Shariah-compliant stocks like the funds;
- ranks the eligible companies and every KMI-30 member on past results.

## 2. The decision this rests on

The source gives prices as traded, so a split looks like a crash; `StockSplitAdjuster` tells them apart by fixed rules. Those rules were corrected twice after the ranking had been run, and the script's header says so; the ranking criteria were not changed. The page says these are past records, not picks: today's list leaves out companies that failed.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Ranking by criteria fixed before the run | — | BE | Built | — | — | — |
| 2 | Ten stocks followed, from one list | — | BE | Built | — | — | — |
| 3 | Split and bonus adjustment | — | BE | Built | — | — | — |
| 4 | Rankings page and KMI-30 badges | — | BE | Built | — | — | — |
