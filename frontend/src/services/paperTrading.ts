import { PageAnswer } from './answers'
import { formatDate, formatPercent } from './format'
import { PaperReason, PaperTrading } from './types/marketData'

// About a year of trading days: before that, luck decides more than the signal
export const DAYS_TO_JUDGE = 250

/** 1034567.8 -> "Rs 1,034,568" */
export function rupees(value: number): string {
  const rounded = Math.round(value)
  return `${rounded < 0 ? '-' : ''}Rs ${Math.abs(rounded).toLocaleString('en-US')}`
}

export const REASON_TEXT: Record<PaperReason, string> = {
  SignalBuy: 'Steady signal said Buy',
  SignalSell: 'Steady signal said Sell',
  StopLoss: 'Price fell 10% below what was paid',
  Split: 'Split or bonus issue: more shares, same worth',
}

/** Paper Trading: is following the signal doing better than holding the KMI-30? Null before there is a day to compare. */
export function paperTradingAnswer(p: PaperTrading): PageAnswer | null {
  // On the first day nothing has been bought on either side
  if (!p.started || p.days.length < 2) return null
  const gap = p.change - p.benchmarkChange
  const comparison = Math.abs(gap) < 0.05
    ? 'level with'
    : `${Math.abs(gap).toFixed(1)} points ${gap > 0 ? 'ahead of' : 'behind'}`
  const early = p.days.length < DAYS_TO_JUDGE

  return {
    answer: `Since ${formatDate(p.startDate!)}, following the steady signal has turned ${rupees(p.startCash)} into ${rupees(p.value)} (${formatPercent(p.change, 1)}), ${comparison} holding the KMI-30.`,
    facts: [
      { label: 'Following the signal', value: formatPercent(p.change, 1), note: `worst fall ${p.worstFall.toFixed(1)}%`, emphasis: true },
      { label: 'Holding the KMI-30', value: formatPercent(p.benchmarkChange, 1), note: `worst fall ${p.benchmarkWorstFall.toFixed(1)}%` },
      { label: 'Cash not invested', value: rupees(p.cash + p.unsettled), note: `${p.holdings.length} of ${p.symbols.length} shares held` },
      { label: 'Trading costs so far', value: rupees(p.feesPaid), note: salesNote(p) },
    ],
    meaning: early
      ? `It is too early to judge: only ${p.days.length} trading days so far, and about ${DAYS_TO_JUDGE} (a year) are needed before the difference means much.`
      : gap > 0
        ? 'The signal has done better than holding over this period, after costs. One period is not proof that it will again.'
        : 'Over this period the trading was not worth it: simply holding the index did as well or better.',
  }
}

function salesNote(p: PaperTrading): string {
  if (p.completedSales === 0) return 'nothing sold yet'
  return `${p.profitableSales} of ${p.completedSales} sale${p.completedSales === 1 ? '' : 's'} made money`
}
