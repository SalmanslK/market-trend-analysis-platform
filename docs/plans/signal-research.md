# Signal research — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** technical signal and trend, track record

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md) and `scripts/research/`:

- tests whether a rule beats holding. The news strategies, policy rate, risk rules and volume tests had their rule and
  pass mark written down before the run; the earlier comparisons (signals, moving averages, news) did not.

## 2. The decision this rests on

Held-back years are looked at once. Only "stronger than cash" passed both periods against holding. Volume confirmation passed both against the price-only signal, but still trailed holding. An idea already tried is listed in [`TRACKER.md`](../../TRACKER.md), *Decided not to do*.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Signals, moving averages and news | — | BE | Built | — | — | — |
| 2 | State Bank policy rate, and how much to hold in stocks | — | BE | Built | — | — | — |
| 3 | Trading volume and fund flows | — | BE | Built | — | — | — |
