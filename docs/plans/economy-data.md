# Economy data — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** nothing

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from `EconomyController`, `EconomyProvider` and [`TRACKER.md`](../../TRACKER.md):

- gives the State Bank policy rate and Pakistan's inflation at `/api/economy`, and to the brief.

## 7. Data

The policy rate and monthly inflation are files in `scripts/research/data/`, updated by hand. Yearly inflation comes from the World Bank, with a saved copy when it is down.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Policy rate and inflation API | — | BE | Built | — | — | — |
| 2 | Used in the brief, to set returns against inflation | — | BE | Built | — | — | — |
