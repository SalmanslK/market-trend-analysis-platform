import { FormEvent, useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { paperTradingApi } from '../services/api/paperTradingApi'
import { PaperTrading as PaperTradingData } from '../services/types/marketData'
import { changeColor, COLORS, daysSince, formatDate, formatNumber, formatPercent, STALE_AFTER_DAYS, SURFACE } from '../services/format'
import { DAYS_TO_JUDGE, paperTradingAnswer, REASON_TEXT, rupees } from '../services/paperTrading'
import AnswerCard from '../components/help/AnswerCard'
import InfoTip from '../components/help/InfoTip'

const cellStyle = { padding: '8px 10px', borderTop: `1px solid ${COLORS.border}`, textAlign: 'right' as const, whiteSpace: 'nowrap' as const }
const headerStyle = { padding: '8px 10px', textAlign: 'right' as const, fontSize: '13px', color: COLORS.muted, whiteSpace: 'nowrap' as const }
const cardStyle = { ...SURFACE, padding: '16px 20px', marginTop: '16px' }
const headingStyle = { fontSize: '1.15rem', marginBottom: '8px' }
const emptyStyle = { color: COLORS.muted, fontSize: '14px' }
const TRADES_SHOWN = 20
const INDEX_COLOR = '#9a5b00'

/** Pretend money following the steady signal on the ten Shariah stocks, against holding the KMI-30. */
export default function PaperTrading() {
  const [account, setAccount] = useState<PaperTradingData | null>(null)
  const [error, setError] = useState(false)
  const [allTrades, setAllTrades] = useState(false)

  const load = useCallback(() => paperTradingApi.get()
    .then((data) => { setAccount(data); setError(false) })
    .catch((err) => {
      console.error('Error loading the paper account:', err)
      setError(true)
    }), [])
  useEffect(() => { load() }, [load])

  const answer = account && paperTradingAnswer(account)
  // Once the chart passes a year, the year matters more than the day
  const dayLabel = (d: string) => new Date(d).toLocaleDateString(undefined, account!.days.length > DAYS_TO_JUDGE
    ? { month: 'short', year: 'numeric' }
    : { day: 'numeric', month: 'short' })
  const trades = account ? (allTrades ? account.trades : account.trades.slice(0, TRADES_SHOWN)) : []

  return (
    <div style={{ padding: '20px' }}>
      <h1>Paper Trading<InfoTip term="paperTrading" /></h1>
      <p style={{ color: COLORS.muted, margin: '6px 0 16px' }}>
        Pretend money that follows the app's steady signal, one day at a time. Nothing here is a real order, and it is not advice.
      </p>

      {error && (
        <p role="alert" style={{ color: COLORS.down }}>
          The paper account couldn't be loaded. Check that the API is running, then reload the page.
        </p>
      )}
      {!account && !error && <p role="status">Loading the paper account…</p>}

      {account && !answer && (
        <AnswerCard
          question="Is following the signal beating the index?"
          answer={account.started
            ? `The account opened on ${formatDate(account.startDate!)}. Its first trades happen at the next trading day's close.`
            : 'The account opens at the next price update. Use "Check for new data" on the Overview to start it now.'}
        />
      )}

      {account && answer && (
        <AnswerCard question="Is following the signal beating the index?" answer={answer.answer} facts={answer.facts} meaning={answer.meaning} />
      )}

      {account?.started && (<>
        <p style={emptyStyle}>
          Worked out up to {formatDate(account.lastDate!)}.
          {daysSince(account.lastDate!) > STALE_AFTER_DAYS && ' A day is added once every share has a confirmed price for it; the account then catches up by itself.'}
        </p>
        {answer && (
          <section aria-labelledby="paper-growth" style={cardStyle}>
            <h2 id="paper-growth" style={headingStyle}>The same money, two ways<InfoTip term="paperTrading" /></h2>
            <p style={emptyStyle}>In millions of rupees.</p>
            <div style={{ height: '320px' }}>
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={account.days} margin={{ top: 5, right: 28, left: 0, bottom: 5 }}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#eeeeee" />
                  <XAxis dataKey="date" minTickGap={40} tickFormatter={dayLabel} />
                  <YAxis domain={['auto', 'auto']} width={56} tickFormatter={(v: number) => `${(v / 1_000_000).toFixed(2)}m`} />
                  <Tooltip formatter={(v: number) => rupees(v)} labelFormatter={(d: string) => formatDate(d)} />
                  <Legend />
                  <Line name="Following the signal" type="monotone" dataKey="value" stroke={COLORS.up} strokeWidth={2.5} dot={false} isAnimationActive={false} />
                  <Line name="Holding the KMI-30" type="monotone" dataKey="benchmarkValue" stroke={INDEX_COLOR} strokeWidth={2} strokeDasharray="6 3" dot={false} isAnimationActive={false} />
                </LineChart>
              </ResponsiveContainer>
            </div>
          </section>
        )}

        <section aria-labelledby="paper-next" style={cardStyle}>
          <h2 id="paper-next" style={headingStyle}>Waiting for the next close<InfoTip term="paperRules" /></h2>
          {account.orders.length === 0 ? <p style={emptyStyle}>Nothing to buy or sell.</p> : (
            <ul style={{ paddingLeft: '20px', lineHeight: 1.7 }}>
              {account.orders.map((o) => (
                <li key={o.symbol}>
                  <strong>{o.side === 'Buy' ? 'Buy' : 'Sell all'} <Link to={`/instrument/${o.symbol}`} style={{ color: COLORS.link }}>{o.symbol}</Link></strong>: {REASON_TEXT[o.reason]} on {formatDate(o.decidedOn)}
                </li>
              ))}
            </ul>
          )}
        </section>

        <section aria-labelledby="paper-holdings" style={cardStyle}>
          <h2 id="paper-holdings" style={headingStyle}>What it holds</h2>
          {account.holdings.length === 0 ? <p style={emptyStyle}>No shares yet: everything is in cash ({rupees(account.cash + account.unsettled)}).</p> : (
            <div style={{ overflowX: 'auto' }}>
              <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: '14px' }}>
                <thead>
                  <tr>
                    <th style={{ ...headerStyle, textAlign: 'left' }}>Share</th>
                    <th style={headerStyle}>Gain or loss<InfoTip term="paperProfit" /></th>
                    <th style={headerStyle}>Worth<InfoTip term="paperValue" /></th>
                    <th style={headerStyle}>Shares</th>
                    <th style={headerStyle}>Paid per share<InfoTip term="paperValue" /></th>
                    <th style={headerStyle}>Price<InfoTip term="price" /></th>
                    <th style={headerStyle}>Bought</th>
                  </tr>
                </thead>
                <tbody>
                  {account.holdings.map((h) => (
                    <tr key={h.symbol}>
                      <td style={{ ...cellStyle, textAlign: 'left' }}><Link to={`/instrument/${h.symbol}`} title={h.name} style={{ color: COLORS.link, fontWeight: 'bold' }}>{h.symbol}</Link></td>
                      <td style={{ ...cellStyle, color: changeColor(h.profitPercent) }}>{formatPercent(h.profitPercent, 1)} ({rupees(h.profit)})</td>
                      <td style={cellStyle}>{rupees(h.value)}</td>
                      <td style={cellStyle}>{h.shares.toLocaleString('en-US')}</td>
                      <td style={cellStyle}>{formatNumber(h.cost)}</td>
                      <td style={cellStyle}>
                        {formatNumber(h.price)}
                        {h.priceDate !== account.lastDate && <div style={{ fontSize: '12px', color: COLORS.muted }}>from {formatDate(h.priceDate)}</div>}
                      </td>
                      <td style={cellStyle}>{formatDate(h.boughtOn)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>

        <section aria-labelledby="paper-trades" style={cardStyle}>
          <h2 id="paper-trades" style={headingStyle}>Every trade</h2>
          {account.trades.length === 0 ? <p style={emptyStyle}>No trades yet.</p> : (<>
            <div style={{ overflowX: 'auto' }}>
              <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: '14px' }}>
                <thead>
                  <tr>
                    <th style={{ ...headerStyle, textAlign: 'left' }}>Date</th>
                    <th style={{ ...headerStyle, textAlign: 'left' }}>Trade</th>
                    <th style={headerStyle}>Price</th>
                    <th style={headerStyle}>Cost of trade<InfoTip term="tradingCost" /></th>
                    <th style={headerStyle}>Gain or loss<InfoTip term="paperProfit" /></th>
                    <th style={{ ...headerStyle, textAlign: 'left' }}>Why</th>
                  </tr>
                </thead>
                <tbody>
                  {trades.map((t, i) => (
                    <tr key={`${t.date}-${t.symbol}-${t.side}-${i}`}>
                      <td style={{ ...cellStyle, textAlign: 'left' }}>{formatDate(t.date)}</td>
                      <td style={{ ...cellStyle, textAlign: 'left' }}>
                        {t.side === 'Buy' ? 'Bought' : t.side === 'Sell' ? 'Sold' : 'Now'} {t.shares.toLocaleString('en-US')} <strong>{t.symbol}</strong>
                      </td>
                      <td style={cellStyle}>{formatNumber(t.price)}</td>
                      <td style={cellStyle}>{rupees(t.fee)}</td>
                      <td style={{ ...cellStyle, color: changeColor(t.profit) }}>{t.profit == null ? '-' : rupees(t.profit)}</td>
                      <td style={{ ...cellStyle, textAlign: 'left' }}>{REASON_TEXT[t.reason]}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {!allTrades && account.trades.length > TRADES_SHOWN && (
              <button type="button" onClick={() => setAllTrades(true)} style={{ marginTop: '10px', padding: '8px 14px', cursor: 'pointer' }}>
                Show all {account.trades.length} trades
              </button>
            )}
          </>)}
        </section>

        <FeeSetting key={account.feePercent} account={account} onSaved={load} />
      </>)}

      {account && (
        <section aria-labelledby="paper-rules" style={cardStyle}>
          <h2 id="paper-rules" style={headingStyle}>The rules it follows<InfoTip term="paperRules" /></h2>
          <ul style={{ paddingLeft: '20px', lineHeight: 1.6, fontSize: '15px', color: COLORS.text }}>
            <li>It looks only at the ten Shariah stocks this app follows: {account.symbols.join(', ')}.</li>
            <li>It buys when a share's steady signal says Buy, with at most a tenth of what the account is worth when it decides, and never adds to a share it holds.</li>
            <li>It sells when the signal says Sell, or when the price closes 10% or more below what was paid. After that loss it waits for a new Buy.</li>
            <li>It decides at one day's close and trades at the next day's close. Money from a sale can be spent the day after.</li>
            <li>The index line buys the KMI-30 on the account's first trading day, pays the same cost, and holds.</li>
            <li>Dividends are left out of both. Every trade is assumed to go through at the closing price; a real one might not.</li>
            <li>Share splits and large bonus issues are allowed for. A small bonus issue (up to about 17%) looks like a fall in price and can cause a sale.</li>
            <li>A recorded day is never changed and the account can't be restarted, so a bad spell can't be hidden.</li>
          </ul>
        </section>
      )}
    </div>
  )
}

function FeeSetting({ account, onSaved }: { account: PaperTradingData; onSaved: () => Promise<void> }) {
  const [value, setValue] = useState(String(account.feePercent))
  const [failed, setFailed] = useState(false)
  const fee = Number(value)
  const valid = value.trim() !== '' && fee >= 0 && fee <= account.maxFeePercent

  const save = async (e: FormEvent) => {
    e.preventDefault()
    if (!valid) return
    try {
      await paperTradingApi.setFee(fee)
      setFailed(false)
      await onSaved()
    } catch (err) {
      console.error('Error saving the trading cost:', err)
      setFailed(true)
    }
  }

  return (
    <section aria-labelledby="paper-fee" style={cardStyle}>
      <h2 id="paper-fee" style={headingStyle}>Cost of each trade<InfoTip term="tradingCost" /></h2>
      <form onSubmit={save} style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: '8px 12px' }}>
        <label htmlFor="paper-fee-input">Percent of every purchase and sale</label>
        <input id="paper-fee-input" type="number" min={0} max={account.maxFeePercent} step="any" value={value} onChange={(e) => setValue(e.target.value)} style={{ width: '90px', padding: '6px', fontSize: '15px' }} />
        <button type="submit" disabled={!valid || fee === account.feePercent} style={{ padding: '7px 14px', cursor: 'pointer' }}>Save</button>
      </form>
      <p style={{ ...emptyStyle, marginTop: '8px' }}>
        {valid ? 'A change applies to later trades only. Set it to what your own broker charges, taxes included.' : `Enter a number from 0 to ${account.maxFeePercent}.`}
      </p>
      {failed && <p role="alert" style={{ color: COLORS.down }}>The cost couldn't be saved. Check that the API is running, then try again.</p>}
    </section>
  )
}
