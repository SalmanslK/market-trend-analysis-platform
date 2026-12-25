import { InstrumentAnalyticsDto, InstrumentType } from './types/marketData'

/** Stocks, gold or cash, for the split of what you own. */
export function holdingKind(a: Pick<InstrumentAnalyticsDto, 'symbol' | 'type' | 'isCash'>): 'Stocks' | 'Gold' | 'Cash' | 'Other' {
  if (a.isCash) return 'Cash'
  if (a.symbol === 'MGF' || a.symbol.startsWith('GOLD')) return 'Gold'
  if ([InstrumentType.Stock, InstrumentType.StockIndex, InstrumentType.MutualFund].includes(a.type)) return 'Stocks'
  return 'Other'
}
