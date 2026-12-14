export interface FundAllocationItem {
  title: string
  percentage: number
  amount: string
  phase?: string | null
  description?: string | null
}

export interface FundAllocationPlan {
  totalBudget: string
  currency: string
  summary?: string | null
  items: FundAllocationItem[]
}

export const budgetSegmentColors = [
  '#2D5F4E', // Deep Sage
  '#D97757', // Terracotta
  '#C99738', // Warm Ochre
  '#4A8B7C', // Soft Pine
  '#6E7F74', // Muted Slate Green
  '#B8725A', // Clay
]

export function budgetColor(index: number) {
  return budgetSegmentColors[index % budgetSegmentColors.length]
}

export function parseBudgetPlanJson(json?: string | null): FundAllocationPlan | null {
  if (!json) return null
  try {
    const parsed = JSON.parse(json) as Partial<FundAllocationPlan>
    if (!parsed || !Array.isArray(parsed.items) || parsed.items.length === 0) return null
    return {
      totalBudget: String(parsed.totalBudget ?? '0.00'),
      currency: parsed.currency || 'USD',
      summary: parsed.summary ?? null,
      items: parsed.items.map(item => ({
        title: String(item.title ?? ''),
        percentage: Number(item.percentage ?? 0) || 0,
        amount: String(item.amount ?? '0.00'),
        phase: item.phase ?? null,
        description: item.description ?? null,
      })),
    }
  } catch {
    return null
  }
}

export function formatPct(value: number) {
  const rounded = Math.round(value * 100) / 100
  return Number.isInteger(rounded) ? `${rounded}%` : `${rounded.toFixed(1)}%`
}

export function toMoneyString(value: number) {
  const safe = Number.isFinite(value) && value >= 0 ? value : 0
  return (Math.round(safe * 100) / 100).toFixed(2)
}

