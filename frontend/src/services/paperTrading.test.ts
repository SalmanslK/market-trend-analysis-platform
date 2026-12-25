import { describe, expect, it } from 'vitest'
import { DAYS_TO_JUDGE, paperTradingAnswer, rupees } from './paperTrading'
import { PaperTrading } from './types/marketData'

const account = (over: Partial<PaperTrading> = {}, days = 30) => ({
  started: true, startDate: '2026-12-24T00:00:00Z', startCash: 1_000_000, value: 1_034_000, cash: 500_000, unsettled: 20_000,
  change: 3.4, benchmarkChange: 5, worstFall: -2, benchmarkWorstFall: -4, feesPaid: 2500, completedSales: 0, profitableSales: 0,
  holdings: [], symbols: ['A', 'B'], days: Array.from({ length: days }, () => ({ date: '', value: 0, benchmarkValue: 0 })), ...over,
}) as unknown as PaperTrading

describe('rupees', () => {
  it('writes whole rupees with the sign first', () => {
    expect(rupees(1034567.8)).toBe('Rs 1,034,568')
    expect(rupees(-500.2)).toBe('-Rs 500')
    expect(rupees(-0.2)).toBe('Rs 0')
  })
})

describe('paperTradingAnswer', () => {
  it('has no answer before there is anything to compare', () => {
    expect(paperTradingAnswer(account({ started: false }, 0))).toBeNull()
    expect(paperTradingAnswer(account({}, 1))).toBeNull()
  })

  it('says how far behind or ahead of the index it is', () => {
    expect(paperTradingAnswer(account())!.answer).toContain('into Rs 1,034,000 (+3.4%), 1.6 points behind holding the KMI-30')
    expect(paperTradingAnswer(account({ change: 7 }))!.answer).toContain('2.0 points ahead of holding')
    expect(paperTradingAnswer(account({ change: 5.01 }))!.answer).toContain('level with holding')
  })

  it('says it is too early until about a year has passed', () => {
    expect(paperTradingAnswer(account())!.meaning).toContain('only 30 trading days')
    expect(paperTradingAnswer(account({}, DAYS_TO_JUDGE))!.meaning).toContain('not worth it')
    expect(paperTradingAnswer(account({ change: 9 }, DAYS_TO_JUDGE))!.meaning).toContain('not proof')
  })

  it('counts money still being settled as cash, and the sales that made money', () => {
    const facts = paperTradingAnswer(account({ completedSales: 3, profitableSales: 1 }))!.facts
    expect(facts[2].value).toBe('Rs 520,000')
    expect(facts[3].note).toBe('1 of 3 sales made money')
    expect(paperTradingAnswer(account())!.facts[3].note).toBe('nothing sold yet')
  })
})
