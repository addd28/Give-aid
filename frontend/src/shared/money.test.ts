import { describe, expect, it } from 'vitest'
import { centsToDecimal, decimalToCents, formatMoney, formatUsd } from './money'

describe('exact en-US money formatting', () => {
  it.each([['1250', '$1,250.00'], ['25.5', '$25.50'], ['0.01', '$0.01'], ['-1250.75', '-$1,250.75'], ['9999999999999999.99', '$9,999,999,999,999,999.99']])('formats %s without losing cents', (value, expected) => {
    expect(formatUsd(value)).toBe(expected)
    expect(formatMoney(value)).toBe(expected)
  })
  it('keeps historical currency explicit without converting its value', () => {
    expect(formatMoney('1250000.00', 'VND')).toBe('VND 1,250,000.00')
    expect(formatUsd(null)).toBe('$0.00')
  })
  it('normalizes decimal strings through integer cents', () => {
    expect(decimalToCents('00025.5')).toBe(2550n)
    expect(centsToDecimal(decimalToCents('9999999999999999.99')!)).toBe('9999999999999999.99')
    expect(centsToDecimal(1n)).toBe('0.01')
    expect(centsToDecimal(-2550n)).toBe('-25.50')
    expect(centsToDecimal(10n + 20n)).toBe('0.30')
  })
  it.each(['1e3', '1,250.00', '0.001', '10000000000000000', 'NaN'])('rejects malformed amount %s', value => {
    expect(decimalToCents(value)).toBeNull()
    expect(formatUsd(value)).toBe('—')
  })
})
