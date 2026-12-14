const decimalPattern = /^(-?)(\d{1,16})(?:\.(\d{1,2}))?$/

// Keep decimal(18,2) exact, including values beyond JavaScript's safe integer range.
export function decimalToCents(value: string): bigint | null {
  const parts = decimalPattern.exec(value)
  if (!parts) return null
  const cents = BigInt(parts[2]) * 100n + BigInt((parts[3] || '').padEnd(2, '0'))
  return parts[1] ? -cents : cents
}

export function centsToDecimal(cents: bigint): string {
  const positive = cents < 0n ? -cents : cents
  return `${cents < 0n ? '-' : ''}${positive / 100n}.${String(positive % 100n).padStart(2, '0')}`
}

export function formatMoney(value: string | null, currency = 'USD'): string {
  const cents = decimalToCents(value || '0')
  if (cents === null) return '—'
  const positive = cents < 0n ? -cents : cents
  const whole = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 }).format(positive / 100n)
  const fraction = String(positive % 100n).padStart(2, '0')
  const prefix = currency === 'USD' ? '$' : `${currency} `
  return `${cents < 0n ? '-' : ''}${prefix}${whole}.${fraction}`
}

export function formatUsd(value: string | null): string { return formatMoney(value, 'USD') }
