import { ArrowDown, ArrowUp, ChartPie, Plus, Sparkles, Trash2 } from 'lucide-react'
import { money } from '../shared/website'
import { budgetColor, formatPct, toMoneyString, type FundAllocationItem, type FundAllocationPlan } from './budgetPlan'
import './budget-plan.css'

interface Props {
  value: FundAllocationPlan | null
  currency?: string
  suggestedBudget?: string | number | null
  disabled?: boolean
  onChange: (next: FundAllocationPlan | null) => void
}

export function BudgetPlanEditor({
  value,
  currency = 'USD',
  suggestedBudget,
  disabled = false,
  onChange,
}: Props) {
  const parsedSuggested = Number(suggestedBudget || 0)
  const items = value?.items ?? []
  const totalBudgetNum = Number(value?.totalBudget || 0)
  const totalPct = items.reduce((sum, item) => sum + (Number(item.percentage) || 0), 0)
  const totalAllocatedAmount = items.reduce((sum, item) => sum + (Number(item.amount) || 0), 0)
  const remainingPct = Math.max(0, Math.round((100 - totalPct) * 100) / 100)
  const isOver = totalPct > 100.05

  function emit(nextTotal: number, nextSummary: string, nextItems: FundAllocationItem[]) {
    if (nextItems.length === 0) {
      onChange(null)
      return
    }
    onChange({
      totalBudget: toMoneyString(nextTotal),
      currency: value?.currency || currency,
      summary: nextSummary || null,
      items: nextItems,
    })
  }

  function updateTotalBudget(raw: string) {
    const nextTotal = Math.max(0, Number(raw) || 0)
    const nextItems = items.map(item => ({
      ...item,
      amount: nextTotal > 0 ? toMoneyString((nextTotal * item.percentage) / 100) : item.amount,
    }))
    emit(nextTotal, value?.summary || '', nextItems)
  }

  function applySuggestedGoal() {
    if (parsedSuggested <= 0) return
    const nextItems = items.map(item => ({
      ...item,
      amount: toMoneyString((parsedSuggested * item.percentage) / 100),
    }))
    emit(parsedSuggested, value?.summary || '', nextItems)
  }

  function addItem() {
    const baseTotal = totalBudgetNum > 0 ? totalBudgetNum : parsedSuggested > 0 ? parsedSuggested : 1000
    const nextPct = items.length === 0 ? 50 : remainingPct > 0 ? remainingPct : 0
    const nextAmt = toMoneyString((baseTotal * nextPct) / 100)
    const stepNum = items.length + 1
    const nextItem: FundAllocationItem = {
      title: '',
      percentage: nextPct,
      amount: nextAmt,
      phase: `Phase ${stepNum}`,
      description: '',
    }
    emit(baseTotal, value?.summary || '', [...items, nextItem])
  }

  function updateItem(index: number, patch: Partial<FundAllocationItem>) {
    const nextItems = items.map((item, i) => (i === index ? { ...item, ...patch } : item))
    emit(totalBudgetNum, value?.summary || '', nextItems)
  }

  function updatePercentage(index: number, raw: string) {
    const pct = Math.min(100, Math.max(0, Number(raw) || 0))
    const amount = totalBudgetNum > 0 ? toMoneyString((totalBudgetNum * pct) / 100) : items[index].amount
    updateItem(index, { percentage: pct, amount })
  }

  function updateAmount(index: number, raw: string) {
    const amt = Math.max(0, Number(raw) || 0)
    const pct = totalBudgetNum > 0
      ? Math.min(100, Math.round((amt / totalBudgetNum) * 10000) / 100)
      : items[index].percentage
    updateItem(index, { amount: raw === '' ? '0.00' : toMoneyString(amt), percentage: pct })
  }

  function moveItem(index: number, delta: -1 | 1) {
    const target = index + delta
    if (target < 0 || target >= items.length) return
    const nextItems = [...items]
    ;[nextItems[index], nextItems[target]] = [nextItems[target], nextItems[index]]
    emit(totalBudgetNum, value?.summary || '', nextItems)
  }

  function removeItem(index: number) {
    const nextItems = items.filter((_, i) => i !== index)
    emit(totalBudgetNum, value?.summary || '', nextItems)
  }

  return (
    <section className="budget-editor" aria-label="Planned Use of Funds Timeline">
      <header className="budget-editor-header">
        <div className="budget-editor-title">
          <span className="budget-editor-icon" aria-hidden="true"><ChartPie size={18} /></span>
          <div>
            <h3>Planned Use of Funds (Timeline)</h3>
            <p>Set planned amounts and percentages for each purpose. Displayed as an estimated allocation timeline.</p>
          </div>
        </div>
        <button type="button" className="button button-outline budget-add-btn" disabled={disabled || items.length >= 20} onClick={addItem}>
          <Plus size={15} aria-hidden="true" /> Add Item
        </button>
      </header>

      {items.length === 0 ? (
        <div className="budget-editor-empty">
          <p>No planned budget breakdown yet. Add timeline items to show donors how funds are planned to be allocated.</p>
          <button type="button" className="button button-outline" disabled={disabled} onClick={addItem}>
            <Plus size={15} aria-hidden="true" /> Create Planned Allocation
          </button>
        </div>
      ) : (
        <>
          <div className="budget-editor-top-row">
            <label className="budget-total-field">
              Total Planned Budget ({value?.currency || currency})
              <input
                type="number"
                min="0"
                step="0.01"
                disabled={disabled}
                value={totalBudgetNum || ''}
                onChange={e => updateTotalBudget(e.target.value)}
                placeholder="3000.00"
              />
            </label>
            {parsedSuggested > 0 && Math.abs(parsedSuggested - totalBudgetNum) > 0.01 && (
              <button
                type="button"
                className="button button-quiet budget-sync-goal"
                disabled={disabled}
                onClick={applySuggestedGoal}
              >
                <Sparkles size={14} aria-hidden="true" /> Sync Goal ({money(toMoneyString(parsedSuggested), currency)})
              </button>
            )}
          </div>

          <label className="budget-summary-field">
            Plan Note (Optional)
            <input
              type="text"
              maxLength={400}
              disabled={disabled}
              value={value?.summary || ''}
              onChange={e => emit(totalBudgetNum, e.target.value, items)}
              placeholder="e.g., Estimated budget plan before campaign completion."
            />
          </label>

          <div className={`budget-meter${isOver ? ' is-over' : Math.abs(totalPct - 100) <= 0.05 ? ' is-complete' : ''}`}>
            <div className="budget-meter-bar" aria-hidden="true">
              {items.map((item, idx) => (
                item.percentage > 0 ? (
                  <span
                    key={idx}
                    style={{
                      width: `${Math.min(100, item.percentage)}%`,
                      backgroundColor: budgetColor(idx),
                    }}
                  />
                ) : null
              ))}
            </div>
            <div className="budget-meter-stats">
              <span>
                Allocated: <strong>{formatPct(totalPct)}</strong> ({money(toMoneyString(totalAllocatedAmount), value?.currency || currency)})
              </span>
              {isOver ? (
                <span className="budget-meter-warn">Exceeds 100% — reduce by {formatPct(totalPct - 100)}</span>
              ) : remainingPct > 0 ? (
                <span>Remaining: <strong>{formatPct(remainingPct)}</strong></span>
              ) : (
                <span className="budget-meter-ok">100% allocated</span>
              )}
            </div>
          </div>

          <ol className="budget-editor-list">
            {items.map((item, index) => (
              <li key={index} className="budget-editor-row">
                <div className="budget-editor-row-head">
                  <span className="budget-step-dot" style={{ backgroundColor: budgetColor(index) }}>
                    {String(index + 1).padStart(2, '0')}
                  </span>
                  <input
                    type="text"
                    className="budget-phase-input"
                    maxLength={80}
                    disabled={disabled}
                    value={item.phase || ''}
                    onChange={e => updateItem(index, { phase: e.target.value })}
                    placeholder={`Phase ${index + 1} (e.g., Preparation)`}
                    aria-label={`Phase label for item ${index + 1}`}
                  />
                  <div className="budget-row-actions">
                    <button
                      type="button"
                      className="budget-icon-btn"
                      title="Move up"
                      aria-label="Move item up"
                      disabled={disabled || index === 0}
                      onClick={() => moveItem(index, -1)}
                    >
                      <ArrowUp size={14} aria-hidden="true" />
                    </button>
                    <button
                      type="button"
                      className="budget-icon-btn"
                      title="Move down"
                      aria-label="Move item down"
                      disabled={disabled || index === items.length - 1}
                      onClick={() => moveItem(index, 1)}
                    >
                      <ArrowDown size={14} aria-hidden="true" />
                    </button>
                    <button
                      type="button"
                      className="budget-icon-btn is-danger"
                      title="Remove item"
                      aria-label="Remove item"
                      disabled={disabled}
                      onClick={() => removeItem(index)}
                    >
                      <Trash2 size={14} aria-hidden="true" />
                    </button>
                  </div>
                </div>

                <div className="budget-editor-row-grid">
                  <label className="budget-purpose-field">
                    Used For (Purpose) *
                    <input
                      type="text"
                      maxLength={150}
                      required
                      disabled={disabled}
                      value={item.title}
                      onChange={e => updateItem(index, { title: e.target.value })}
                      placeholder="e.g., School bags & learning supplies"
                    />
                  </label>
                  <label className="budget-num-field">
                    Percent (%)
                    <input
                      type="number"
                      min="0"
                      max="100"
                      step="0.5"
                      disabled={disabled}
                      value={item.percentage}
                      onChange={e => updatePercentage(index, e.target.value)}
                    />
                  </label>
                  <label className="budget-num-field">
                    Amount ({value?.currency || currency})
                    <input
                      type="number"
                      min="0"
                      step="0.01"
                      disabled={disabled}
                      value={item.amount}
                      onChange={e => updateAmount(index, e.target.value)}
                    />
                  </label>
                </div>

                <label className="budget-desc-field">
                  Details (Optional)
                  <input
                    type="text"
                    maxLength={600}
                    disabled={disabled}
                    value={item.description || ''}
                    onChange={e => updateItem(index, { description: e.target.value })}
                    placeholder="Explain what this budget portion covers…"
                  />
                </label>
              </li>
            ))}
          </ol>
        </>
      )}
    </section>
  )
}

