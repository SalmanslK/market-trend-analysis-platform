# Market Trend Analysis Platform

A web app, run on your own computer, that tracks Pakistani market instruments for ordinary investors: the KSE-100
and KMI-30, Meezan funds, gold (Pakistan and international), USD/PKR and ten Shariah-compliant stocks. It shows
prices, rule-based signals, news mood and honest backtests in plain language. Everything is rules over closing
prices, volumes and headlines, except the on-demand Market brief, which Claude Code on the user's Claude plan writes
from the app's own figures. Signals describe the past; they are not predictions or advice.

Backend: .NET 10 (API and Worker, EF Core on PostgreSQL). Website: React 18, TypeScript, Vite and Recharts.

## Prerequisites

.NET SDK 10, Node.js 20+, PostgreSQL 16+ and the EF Core tools (`dotnet tool install --global dotnet-ef`). First-time
setup (database password in user secrets, PostgreSQL, schema, first data load) is in
[`SETUP_CHECKLIST.md`](SETUP_CHECKLIST.md#prerequisites), sections 1 to 5.

## Start and stop

Double-click **`start-app.cmd`** in the repository root. It starts PostgreSQL, builds the backend, starts the API
(port 5000), the Worker and the website, and opens http://localhost:3000. **`stop-app.cmd`** stops it all. Logs are
in `logs/`; `start-app` also backs up the database to `backups/` once a day.

From a terminal or script, call the PowerShell files directly (the `.cmd` wrappers pause at the end):

```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/start-app.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/stop-app.ps1
```

Set `MARKET_ANALYTICS_NO_BROWSER=1` to start without opening a browser.

## Build and test

Stop the app before building the backend: the running API and Worker lock their DLLs.

```
dotnet build backend/MarketAnalytics.sln
dotnet test backend/MarketAnalytics.sln
cd frontend && npm install && npm run lint && npm test && npm run build
```

GitHub Actions (`.github/workflows/ci.yml`) runs the backend tests and the three website steps on every push to
`main` and every pull request.

## Where the detail is

| Document | What it holds |
|---|---|
| [`SETUP_CHECKLIST.md`](SETUP_CHECKLIST.md) | Setup, every feature and page, and all research results |
| [`TRACKER.md`](TRACKER.md) | What is done, what is left (the only plan) and what was decided against |
| [`docs/`](docs/) | System overview, architecture, defects, open questions and plans |
| [`CLAUDE.md`](CLAUDE.md) | Layout, commands and the rules for working on the code |
