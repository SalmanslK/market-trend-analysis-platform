# Market brief — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** technical signal and trend, news, economy data

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Market brief*, and `DailyBriefService`, `ClaudeCodeBriefWriter`, `HistoricalOutlook`:

- writes a one-page brief in plain words, on request, from the app's own figures.

## 2. The decision this rests on

The only AI in the app. It runs on the owner's Claude plan, so there is no API key or extra charge. It may use only the given figures or pages it cites, and gives no buy or sell instructions.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Gather the facts, and save them with the brief | — | BE | Built | — | — | — |
| 2 | What followed similar days in the past | — | BE | Built | — | — | — |
| 3 | Write it with Claude Code | — | BE | Built | — | — | — |
| 4 | Brief page and PDF export | — | BE | Built | — | — | — |
