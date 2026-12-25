# Live record — Design

**Status:** `In progress` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** technical signal and trend, stronger than cash

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Stronger than cash, and the forward record*, `SignalRecorder` and [`TRACKER.md`](../../TRACKER.md):

- saves each day's signals after every price update and scores them 20 trading days later.

## 2. The decision this rests on

A reading is never written for an older date, so nothing is recorded with hindsight.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Save each day's signals | — | BE | Built | — | — | — |
| 2 | Score them on Track Record | — | BE | Built | — | — | — |
| 3 | First results shown, after 20 trading days of saved signals | — | BE | In progress | — | — | — |
| 4 | Judge the record, and rerun the signal research on prices after November 2026 | — | BE | Not started | — | — | — |
