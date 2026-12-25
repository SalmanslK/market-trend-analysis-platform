# Alerts (what changed) — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** technical signal and trend, news

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Alerts*, and `AlertService`:

- lists the days a signal or the trend changed side, and can notify in the browser while the app is open.

## 2. The decision this rests on

Nothing is stored: the list is recomputed, so it always matches the current rules and data.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Recompute the changes | — | BE | Built | — | — | — |
| 2 | Overview list and browser notifications | — | BE | Built | — | — | — |
