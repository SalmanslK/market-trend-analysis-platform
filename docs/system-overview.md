# Market Analytics — system overview

## What it is

A web app, run on one person's own computer, that follows Pakistani market instruments for an ordinary
investor: the KSE-100 and KMI-30 indices, Meezan funds (stock, balanced and gold funds, and the cash and income
funds), gold in Pakistan and worldwide, USD/PKR, and ten Shariah-compliant stocks. It shows prices and charts,
rule-based signals, the mood of recent news, and honest backtests, all in plain words with the answer first. It
describes the past; it never gives advice or predictions, and it places no trades. Everything is rules over
closing prices, volumes and headlines, except the on-demand **Market brief**, which Claude Code on the user's own
Claude plan writes from the app's figures. The instrument list, every page and all research results are in
[`SETUP_CHECKLIST.md`](../SETUP_CHECKLIST.md); what is done and left is [`TRACKER.md`](../TRACKER.md).

## Vocabulary

The project has no FSD; these are the words the app and [`SETUP_CHECKLIST.md`](../SETUP_CHECKLIST.md) use. Each
term the website shows has its plain-language explanation in `frontend/src/services/glossary.ts`.

- **Instrument** — one thing the app follows: an index, a fund, gold, the dollar rate or a stock.
- **Low-risk fund** — a cash or income fund (`Instrument.LowRiskKind`); it gets no signals or backtests.
- **Payout adjustment** — a fund's payouts (dividends) treated as reinvested, so its returns are not understated.
- **Signal** — Buy, Hold or Sell (with Strong Buy and Strong Sell), scored by fixed rules over closing prices
  (`SignalRules`). The **technical** signal reads prices; the **news** signal reads the news mood; the
  **combined** signal joins both.
- **Long-term trend** — whether the instrument is in a rising or falling trend, from long moving averages.
- **News mood** — a rule-based score of the last 7 days' headlines about an instrument or group.
- **Stronger than cash** — stay in an instrument only while its last 12 months beat the Meezan Cash Fund; the one
  rule that passed the project's pre-registered research.
- **Track Record** — how acting on the signals or the trend would have done against simply holding (backtests).
- **Live record** — each day's signals saved going forward (`SignalSnapshots`) and scored later, so they are judged
  without hindsight.
- **Paper trading** — a pretend account that acts on the steady signal from the day it opened, against holding the
  KMI-30 ([plan](plans/paper-trading.md)). No real orders.
- **Market brief** — a one-page plain-words summary, written on request from the app's own figures.

## Users and roles

One user: the person running the app on their own computer. There are no accounts, logins or roles, and
nothing is restricted. Holdings and preferences are saved only in that person's browser.

## Main flows

1. **Start the app** — `scripts/start-app.ps1` starts PostgreSQL, the API (which brings the database schema up to
   date), the Worker and the website, and backs the database up once a day.
2. **Data arrives** — the Worker fetches prices, payouts and volumes every 6 hours and news every hour; the
   "Check for new data" button runs the same update on demand. After each price update the day's signals are
   saved to the Live record.
3. **Look at the markets** — the Overview gives the answer first for every instrument; an instrument's page gives
   its chart, signal and reasons, trend, metrics and news.
4. **Check what would have worked** — Track Record (signals and trend against holding) and Portfolio (mixes of
   stocks, gold and cash).
5. **Follow your own holdings** — My Holdings values what the person owns, with signals and the split.
6. **Read a brief** — the Brief page asks Claude Code for a plain-words brief; a separate cloud routine sends a
   morning brief to the phone (see [`TRACKER.md`](../TRACKER.md), *Outside the repository*).

## Systems it talks to

| System | What crosses the boundary |
|---|---|
| Sarmaaya (`beta-restapi.sarmaaya.pk`) | In: daily index, fund, stock, gold (Pakistan) and USD/PKR prices; trading volumes; fund sizes and payouts; KMI-30 membership |
| Currency API (via `cdn.jsdelivr.net`) | In: the international gold price (XAU in USD) |
| Google News RSS and business feeds (Dawn, Business Recorder, Tribune) | In: headlines for the news mood |
| World Bank API | In: Pakistan's yearly inflation, kept for a day with a saved copy as fallback |
| Claude Code (`claude -p`, on this computer) | Out: the app's facts for one brief; in: the written brief |
| PostgreSQL (local, portable install) | The app's own store: prices, news, payouts, volumes, briefs, update log, Live record |

The policy rate and monthly inflation are files kept in the repository (`scripts/research/data/`, copied next
to the API), not a live feed.
