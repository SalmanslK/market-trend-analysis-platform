# Phone brief — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** market brief

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from [`SETUP_CHECKLIST.md`](../../SETUP_CHECKLIST.md), *The brief without the PC*, and `.claude/skills/pakistan-market-brief/`:

- sends a morning brief to the phone on weekdays, without this PC.

## 2. The decision this rests on

Its writing rules must equal the app's; `CloudBriefTests` fails when they differ. The routine itself lives outside the repository ([`TRACKER.md`](../../TRACKER.md), *Outside the repository*).

## 8. Known limits

It has fewer facts than the app's brief: no policy rate, inflation, signals, news mood or fund sizes.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Gather most of the app's facts without the database | — | BE | Built | — | — | — |
| 2 | The skill and its test cases | — | BE | Built | — | — | — |
| 3 | The weekday cloud routine | — | BE | Built | — | — | — |
