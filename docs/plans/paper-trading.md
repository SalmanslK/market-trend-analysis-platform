# Paper trading — Design

**Status:** `Built` · **Owner:** Developer · **FSD:** — · **Checked against:** no FSD (personal project) · **FE guide:** — · **Depends on:** Steady signal, Shariah stocks, Live record

## 1. What it is for

Shows what following the app's own steady signal would do to a pretend Rs 1,000,000, from the day it starts, against
simply holding the KMI-30. It is a forward test like the Live record, with money, costs and position sizes added. It
places no real orders and is not advice.

## 2. The decision this rests on

The rules are fixed here before any result exists, and the record is only ever added to: a trading day is worked out
once, from prices up to that day, and never again. There is no "start again" button, because restarting after a bad
spell would make the record look better than it was.

*Why not a backtest page too:* Track Record already shows how the signal did in the past.

## 3. Rules

| Rule | Value |
|---|---|
| Shares | The ten companies in `TrackedStocks`. Funds, indices, gold and cash funds are left out |
| Buy | The steady signal says Buy or Strong Buy and the share is not held |
| Sell | The steady signal says Sell or Strong Sell, or the close is 10% or more below the buying price |
| After a 10% stop | No new purchase until the signal has stopped saying Buy at least once |
| Size | At most 10% of the account's value at the time of the decision; never adds to a holding. Strongest score first when cash is short |
| Timing | Decided at one day's close, traded at the next day's close |
| Cost | 0.5% of every purchase and sale; the user can change it (0 to 5%), for later trades only |
| Settlement | Money from a sale can be spent from the next trading day (T+1) |
| Compared with | The KMI-30, bought at the first close after the start, for the same cost, and held |

## 4. Flows

- **After each price update** (the Worker's, and the refresh button's) `PaperTrader.RunAsync` works through every
  trading day not yet done, oldest first. Trading days are the KMI-30's. The first run opens the account on the latest
  day that need not wait for a price (below).
- **A day is worked out only when its prices are final:** the index and every share have been downloaded successfully
  since 6 pm Pakistan time that day, and every share has a price for it. A share that downloaded but still has no price
  after four later trading days counts as not traded (suspended). A failed download makes the account wait, however
  long it takes.
- **One day:** money from the last day's sales settles; the orders decided at the previous close are filled; the
  account is valued; new orders are decided.
- **No price that day:** a sale waits for the next day; a purchase is dropped.
- **A move larger than PSX allows in a day** (`StockSplitAdjuster.IsJump`) is a source error or a split. The price
  update leaves the prices from the jump on out until there are five of them, enough to see whether the new level is
  steady: a split the account has followed can't be undone. A jump that stays unadjusted counts as no price that day,
  and so do the days up to a second jump within five. The index's days wait in the same way, and those
  between two jumps are left out as trading days.
- **Split or large bonus issue** (a move beyond -15% or +18%)**:** the price update rescales the share's whole history. The saved holding is rescaled the
  same way, the part of a share left over is paid out in cash, and the trade list says so.
- **A share taken off the list while held** is still downloaded, valued and sold, but not bought again. It never makes
  the account wait, because its source may be gone for good; without new prices it stays at its last one.
- **Two writers at once** (Worker and button): each day has a unique row, so the second write fails as a whole and is
  tried again, finding nothing left to do.

## 5. Where each class lives

- `Domain/Entities`: `PaperAccount`, `PaperHolding`, `PaperOrder`, `PaperTrade`, `PaperDay`.
- `Application/Services/PaperTradingEngine`: the rules above for one day, with no database.
- `Application/Interfaces/Services/ITradeBroker` and `Application/Services/PaperBroker`: who carries out an order. **A
  real broker later is another `ITradeBroker`;** the engine records only the fills it is given, so a partial or refused
  order is handled already. No public PSX broker API was found (December 2026), and the rules on automated trading
  for individuals need checking first.
- `Infrastructure/Updates/PaperTrader`: loads prices and signals, runs the engine, saves.
- `frontend/src/pages/PaperTrading.tsx`; its wording in `services/paperTrading.ts`.

Signals and prices come from `SignalHistory`, `SignalRules` and `PriceHistory`, never recomputed here.

## 6. API surface

| Endpoint | Returns |
|---|---|
| `GET /api/paper-trading` | The account, holdings, waiting orders, trades and daily values; `started: false` before the first run |
| `PUT /api/paper-trading/fee` | 204; 400 outside 0 to 5%; 404 before the first run |

## 7. Data and migrations

One migration adds five tables. `PaperDays` is unique on account and date, which is what stops a day being recorded
twice.

## 8. Known limits

- While one of the ten shares is suspended, or after a split, the account runs up to four trading days behind.
- A price error that stays steady for five days or more is still taken for a split.
- Dividends are in neither the share prices nor the index, so both sides read low.
- Every order is assumed to fill at the close. On a day locked at its price limit a real one might not.
- A split during a suspension of more than 7 days is not recognised by `StockSplitAdjuster`, so it would look like a
  large loss.
- A bonus issue too small to stand out from ordinary moves (up to about 17%, or somewhat more when days are missing
  or prices are moving fast) is not recognised either: the share looks
  as if it fell, and the 10% stop can sell it.
- On the day of a split, the share's own small move that day is counted as part of the split.

## 9. Tasks

| # | Task | FSD | Role | Status | Jira | PR | Merged |
|---|---|---|---|---|---|---|---|
| 1 | Engine, broker interface and the paper broker | — | BE | Built | — | #21 | 2026-12-26 |
| 2 | Tables, migration and the daily run after each price update | — | BE | Built | — | #21 | 2026-12-26 |
| 3 | API endpoints | — | BE | Built | — | #21 | 2026-12-26 |
| 4 | Paper Trading page, tips and Guide entries | — | BE | Built | — | #21 | 2026-12-26 |
