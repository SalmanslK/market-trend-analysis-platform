# Independent checks of the figures — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** all of the features it checks

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *Independent checks*, and `scripts/verify/`:

- recomputes the signals and headline figures without the app's code and lists any difference.

## 2. The decision this rests on

Plain Python with no packages, so the checks share no code with what they check. The technical check starts from the app's cleaned prices, and the news check lists the app's own scores for reading.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Technical signals | — | BE | Built | — | — | — |
| 2 | Headline figures against the source | — | BE | Built | — | — | — |
| 3 | News mood, listed for reading by hand | — | BE | Built | — | — | — |
