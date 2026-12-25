# Archive

Closed history, written once and not maintained. **Nothing here is a current rule.** Which live
document each archive file belongs to is the table in [the Book's rules for documents](../../.claude/book/docs.md#current-state-not-history).

## Fixed

| Id | Sev | Status | Type | Source | Defect | Where | Note |
|---|---|---|---|---|---|---|---|
| D1 | 🔵 | Fixed | bug | code-review: branch chore/docs-baseline-plans | My Holdings counts company shares as "Other", not "Stocks", in the split. | `frontend/src/pages/Holdings.tsx`, `kind()` | It lists only indices and funds as stocks. Read from the code, not run. Fix: add `InstrumentType.Stock`. *found 2026-12-25* · fixed 2026-12-26, 02d223e |
