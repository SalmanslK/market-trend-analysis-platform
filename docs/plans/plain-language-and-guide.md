# Plain-language summaries and the Guide — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** technical signal and trend

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from `frontend/src/services/plainLanguage.ts`, `answers.ts`, `glossary.ts` and the Guide page:

- puts the answer first, in plain words, on most pages;
- explains the terms in the Guide and in ⓘ tips.

## 2. The decision this rests on

The Guide and the tips that name a glossary term both read `glossary.ts`, so those cannot disagree. The standard metrics' tips are the back end's own texts, in `TechnicalMetrics`: a change to a term in both, such as RSI, is made in both. A new number needs its tip.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Plain-words summaries | — | BE | Built | — | — | — |
| 2 | Guide and ⓘ tips from one glossary | — | BE | Built | — | — | — |
| 3 | Answer-first home page | — | BE | Built | — | — | — |
