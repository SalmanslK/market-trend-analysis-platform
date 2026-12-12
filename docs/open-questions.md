# Open questions — what the requirements do not settle

**Status:** `Live` · **Owner of the record:** whoever raises the question

## How to use it

Every open question carries a recommendation, which is what gets built unless the Answer says
otherwise. Each has a **State** on one line under its heading — `OPEN · NOT POSTED`, `OPEN · POSTED`,
`ANSWERED · THREAD ONLY` or `RESOLVED` — with its fields ([the Book's rules for
documents](../.claude/book/docs.md#questions)). A RESOLVED question moves to
[`archive/questions-resolved.md`](archive/questions-resolved.md), leaving one line under *Resolved*.

### Which document wins

| Conflict | Wins |
|---|---|
| The FSD against any other document | Not applicable: personal project, no FSD |
| The user's answer in a conversation against any document | The user's answer; then fix the document |
| [`CLAUDE.md`](../CLAUDE.md) against any other document, on a rule | `CLAUDE.md` |
| [`SETUP_CHECKLIST.md`](../SETUP_CHECKLIST.md) against [`TRACKER.md`](../TRACKER.md), on how a feature behaves | `SETUP_CHECKLIST.md` (the detailed reference) |
| [`TRACKER.md`](../TRACKER.md) against any other document, on what is done, left or decided against | `TRACKER.md` |
| [`README.md`](../README.md) or [`TechnicalDocumentation.md`](../TechnicalDocumentation.md) against any of the above | The other document: these two describe the original plan ([Q1](#q1--readme-and-technical-documentation-describe-the-original-plan)) |

## Still open

### The open questions in full

Each one is a `#### Q<n> · <title>` heading, then `**State:** OPEN · NOT POSTED · **Posted:** — ·
**Answered:** — · **In FSD text:** not yet · **Thread resolved:** no`, the question in plain words, and its
recommendation. With no FSD, a question is put to the user, never posted.

#### Q1 · README and technical documentation describe the original plan

**State:** OPEN · NOT POSTED · **Posted:** — · **Answered:** — · **In FSD text:** not yet · **Thread resolved:** no

`README.md` and `TechnicalDocumentation.md` describe the app as first planned (PostgreSQL or SQL Server,
Hangfire, authentication later, a few endpoints and pages) rather than as built. The Book makes `README.md` the
owner of how to run and build the app. Should `README.md` be rewritten to the app as it is, and
`TechnicalDocumentation.md` be retired to `docs/archive/`?

**Recommendation:** yes to both: a short `README.md` that says what the app is, how to start it and where the
detail lives (`SETUP_CHECKLIST.md`, `TRACKER.md`), and `TechnicalDocumentation.md` moved to the archive as history.

#### Q2 · Is the README roadmap still the plan?

**State:** OPEN · NOT POSTED · **Posted:** — · **Answered:** — · **In FSD text:** not yet · **Thread resolved:** no

`README.md`'s roadmap lists "User dashboards & saved views" and "Portfolio analytics" as later phases. Neither is
in `TRACKER.md`'s *Left to do*, and parts of both exist (My Holdings, the Portfolio page, settings saved in the
browser). Are they still planned work?

**Recommendation:** treat them as not planned; `TRACKER.md`'s *Left to do* is the list of agreed work, and a new
idea gets a row there and a plan when the user asks for it.

## Answered, waiting for the FSD text

The BA has answered in the thread; the FSD text does not say it yet. The code follows the answer.

## Superseded

## Resolved
