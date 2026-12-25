# Start, stop, backup and CI — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** the documents and code on 2026-12-25 (no FSD) · **FE guide:** — · **Depends on:** nothing

Built before the Book; this plan was written afterwards from the project's documents and the code's structure, not from a line-by-line check of the code.

## 1. What it does

`[INFERRED]` from `scripts/start-app.ps1`, `stop-app.ps1`, `backup-db.ps1` and `.github/workflows/ci.yml`:

- starts and stops the database, API, Worker and website together;
- backs the database up once a day and keeps the newest 14.

## 2. The decision this rests on

Only the API applies database changes, and the Worker starts after it is ready, so new code needs no manual database step.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Start and stop scripts | — | BE | Built | — | — | — |
| 2 | Daily backup, waiting for PostgreSQL first | — | BE | Built | — | — | — |
| 3 | CI for the back end and website | — | BE | Built | — | — | — |
