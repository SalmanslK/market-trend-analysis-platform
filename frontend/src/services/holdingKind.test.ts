import { describe, expect, it } from 'vitest'
import { holdingKind } from './holdingKind'
import { InstrumentType } from './types/marketData'

describe('holdingKind', () => {
  it.each([
    ['LUCK', InstrumentType.Stock, false, 'Stocks'], // a company's shares
    ['KMIF', InstrumentType.MutualFund, false, 'Stocks'],
    ['KSE100', InstrumentType.StockIndex, false, 'Stocks'],
    ['MGF', InstrumentType.MutualFund, false, 'Gold'],
    ['GOLDPK', InstrumentType.Commodity, false, 'Gold'],
    ['MCF', InstrumentType.MutualFund, true, 'Cash'],
    ['USDPKR', InstrumentType.Forex, false, 'Other'],
  ] as const)('%s counts as the right kind', (symbol, type, isCash, kind) => {
    expect(holdingKind({ symbol, type, isCash })).toBe(kind)
  })
})
