# Archive

Closed history, written once and not maintained. **Nothing here is a current rule.** Which live
document each archive file belongs to is the table in [the Book's rules for documents](../../.claude/book/docs.md#current-state-not-history).

## Resolved

#### Q1 · README and technical documentation describe the original plan

**State:** RESOLVED · **Posted:** — · **Answered:** 2026-12-12, owner · **In FSD text:** n/a (no FSD) · **Thread resolved:** —

`README.md` and `TechnicalDocumentation.md` describe the app as first planned (PostgreSQL or SQL Server,
Hangfire, authentication later, a few endpoints and pages) rather than as built. The Book makes `README.md` the
owner of how to run and build the app. Should `README.md` be rewritten to the app as it is, and
`TechnicalDocumentation.md` be retired to `docs/archive/`?

**Recommendation:** yes to both: a short `README.md` that says what the app is, how to start it and where the
detail lives (`SETUP_CHECKLIST.md`, `TRACKER.md`), and `TechnicalDocumentation.md` moved to the archive as history.

**Answer:** yes. `README.md` is rewritten short and current; `TechnicalDocumentation.md` moved to
[`docs/archive/TechnicalDocumentation.md`](TechnicalDocumentation.md) as closed history.

#### Q2 · Is the README roadmap still the plan?

**State:** RESOLVED · **Posted:** — · **Answered:** 2026-12-12, owner · **In FSD text:** n/a (no FSD) · **Thread resolved:** —

`README.md`'s roadmap lists "User dashboards & saved views" and "Portfolio analytics" as later phases. Neither is
in `TRACKER.md`'s *Left to do*, and parts of both exist (My Holdings, the Portfolio page, settings saved in the
browser). Are they still planned work?

**Recommendation:** treat them as not planned; `TRACKER.md`'s *Left to do* is the list of agreed work, and a new
idea gets a row there and a plan when the user asks for it.

**Answer:** no. `TRACKER.md`'s *Left to do* is the only plan; the README has no roadmap and points to `TRACKER.md`.
