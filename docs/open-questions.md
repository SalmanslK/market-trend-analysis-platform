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

## Still open

### The open questions in full

Each one is a `#### Q<n> · <title>` heading, then `**State:** OPEN · NOT POSTED · **Posted:** — ·
**Answered:** — · **In FSD text:** not yet · **Thread resolved:** no`, the question in plain words, and its
recommendation. With no FSD, a question is put to the user, never posted.

## Answered, waiting for the FSD text

The BA has answered in the thread; the FSD text does not say it yet. The code follows the answer.

## Superseded

## Resolved

### Documents

- [Q1](archive/questions-resolved.md#q1--readme-and-technical-documentation-describe-the-original-plan) — `README.md` describes the app as built (what it is, how to start, build and test it, where the detail is); `TechnicalDocumentation.md` is closed history in `archive/`.
- [Q2](archive/questions-resolved.md#q2--is-the-readme-roadmap-still-the-plan) — `TRACKER.md`'s *Left to do* is the only plan; no other document keeps a roadmap.
