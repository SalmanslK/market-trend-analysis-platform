# News, news mood and the combined signal — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** technical signal and trend

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Market news*, and `Infrastructure/News`, `NewsSentimentAnalyzer`, `NewsTopicClassifier`:

- collects headlines every hour and scores them by fixed rules, from each instrument's point of view;
- gives a combined signal only when price and news clearly agree.

## 2. The decision this rests on

No AI: the matched words can be shown. Research found that news describes moves already made and does not predict, so it stays a description; `Features:News` hides it in the app, while the Worker goes on collecting.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Collect from publisher feeds and Google News, storing each story once | — | BE | Built | — | — | — |
| 2 | Topics, and direct against background stories | — | BE | Built | — | — | — |
| 3 | Rule-based mood | — | BE | Built | — | — | — |
| 4 | News and combined signals | — | BE | Built | — | — | — |
| 5 | News page by group; company news read from the company's side | — | BE | Built | — | — | — |
