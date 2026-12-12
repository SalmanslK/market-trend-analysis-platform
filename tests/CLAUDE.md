# Tests — rules for the tests

Loaded when you work in the tests folder. The Book's rules for tests come first, the same in every
project, imported from `.claude/book/`; this project's own follow them. The reasoning is in
[`docs/architecture.md`](../docs/architecture.md).

@../.claude/book/tests.md

# This project's own rules for its tests

## How tests are written

- **This folder holds no tests.** The back-end tests are `backend/MarketAnalytics.Tests` (xUnit, its own
  `Assert`, no mocking library: hand-written fakes such as `FakeAnalytics` in `ForwardRecordTests.cs`); the
  front-end tests are Vitest files beside the code, `frontend/src/services/<name>.test.ts`. These rules apply to
  both.
- A test that needs a database uses EF Core's in-memory provider with a fresh name per test
  (`InMemoryDb()` in `ForwardRecordTests.cs`), never the real PostgreSQL database.
- **No test counts queries yet**, so there is no test to copy for the Book's fixed-query-count rule; repositories
  load one instrument's whole series in one query and the calculations run in memory
  ([`docs/architecture.md`](../docs/architecture.md), *LINQ method syntax*).
- Plain-language helpers (`plainLanguage.ts`, `answers.ts` and the like) get Vitest tests
  ([`CLAUDE.md`](../CLAUDE.md), *Writing for users*).

## Choosing what to run

- Both suites are fast; run both whole: `dotnet test backend/MarketAnalytics.sln` (stop the app first: the running
  API and Worker lock their DLLs) and `cd frontend && npm run lint && npm test && npm run build`, which is what
  CI runs (`.github/workflows/ci.yml`).
- One area: `dotnet test backend/MarketAnalytics.sln --filter "FullyQualifiedName~NewsTests"` (one test class per
  area, named `<Area>Tests`); `cd frontend && npx vitest run src/services/answers.test.ts`.

## Rule tests

`CloudBriefTests` in `backend/MarketAnalytics.Tests/BriefTests.cs` reads
`.claude/skills/pakistan-market-brief/references/writing-rules.md` from the repository (walking up from the test's
output folder) and fails unless it matches `ClaudeCodeBriefWriter.SystemPrompt`, so the phone brief and the app's
brief keep the same writing rules. `SafetyNetTests` checks hand-entered payout migrations by reflection. There are
no layering or naming rule tests.
