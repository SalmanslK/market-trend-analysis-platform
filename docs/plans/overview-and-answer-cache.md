# Overview tabs and answer cache — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** technical signal and trend, news

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), and `DataCache`, `CacheWarmer`:

- groups the Overview into Markets, Funds and Shariah stocks;
- keeps slow answers until new data arrives, for 30 minutes at most, and refreshes them in the background.

## 2. The decision this rests on

Answers are recomputed from raw prices and kept only in memory, so they always match the current rules.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Overview tabs | — | BE | Built | — | — | — |
| 2 | Answer cache and its background refresh | — | BE | Built | — | — | — |
