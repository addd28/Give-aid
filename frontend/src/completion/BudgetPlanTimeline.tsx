import { ChartPie, Sparkles } from 'lucide-react'
import { money } from '../shared/website'
import { budgetColor, formatPct, type FundAllocationPlan } from './budgetPlan'
import './budget-plan.css'

export function BudgetPlanTimeline({
  plan,
  compact = false,
}: {
  plan: FundAllocationPlan
  compact?: boolean
}) {
  const totalPct = plan.items.reduce((sum, item) => sum + (Number(item.percentage) || 0), 0)

  return (
    <div className={`budget-timeline-shell${compact ? ' is-compact' : ''}`} lang="en-US">
      <div className="budget-summary-card">
        <div className="budget-summary-top">
          <div>
            <span className="budget-estimate-badge">
              <Sparkles size={13} aria-hidden="true" />
              Planned Budget Allocation · Estimate
            </span>
            <p className="budget-summary-copy">
              {plan.summary || 'Estimated allocation plan showing how campaign funds are intended to be used.'}
            </p>
          </div>
          <div className="budget-total-callout">
            <span>Planned Budget</span>
            <strong>{money(plan.totalBudget, plan.currency)}</strong>
            <small>{plan.items.length} {plan.items.length === 1 ? 'stage' : 'stages'} · {formatPct(totalPct)}</small>
          </div>
        </div>

        <div className="budget-stacked-bar" role="img" aria-label={`Planned allocation breakdown totaling ${formatPct(totalPct)}`}>
          {plan.items.map((item, idx) => (
            item.percentage > 0 ? (
              <span
                key={idx}
                style={{
                  width: `${Math.max(2, item.percentage)}%`,
                  backgroundColor: budgetColor(idx),
                }}
                title={`${item.title}: ${formatPct(item.percentage)} (${money(item.amount, plan.currency)})`}
              />
            ) : null
          ))}
        </div>

        <div className="budget-legend">
          {plan.items.map((item, idx) => (
            <span key={idx} className="budget-legend-chip">
              <i style={{ backgroundColor: budgetColor(idx) }} aria-hidden="true" />
              <strong>{formatPct(item.percentage)}</strong>
              <span>{item.title}</span>
            </span>
          ))}
        </div>
      </div>

      <div className="budget-timeline-heading">
        <h3><ChartPie size={17} aria-hidden="true" /> Allocation Timeline</h3>
        <span>Estimated plan</span>
      </div>

      <ol className="budget-timeline-list" aria-label="Planned use of funds timeline">
        {plan.items.map((item, idx) => {
          const accent = budgetColor(idx)
          return (
            <li key={idx} className="budget-timeline-step">
              <div className="budget-timeline-rail" aria-hidden="true">
                <span className="budget-timeline-node" style={{ backgroundColor: accent }}>
                  {String(idx + 1).padStart(2, '0')}
                </span>
                {idx < plan.items.length - 1 && <span className="budget-timeline-line" />}
              </div>
              <article className="budget-timeline-card">
                <header className="budget-timeline-card-head">
                  <div className="budget-timeline-card-titles">
                    {item.phase && <span className="budget-phase-pill">{item.phase}</span>}
                    <h4>{item.title}</h4>
                  </div>
                  <div className="budget-timeline-figures">
                    <strong>{money(item.amount, plan.currency)}</strong>
                    <span className="budget-pct-pill" style={{ backgroundColor: `${accent}18`, color: accent }}>
                      {formatPct(item.percentage)}
                    </span>
                  </div>
                </header>
                <div className="budget-step-bar" aria-hidden="true">
                  <span style={{ width: `${Math.min(100, Math.max(2, item.percentage))}%`, backgroundColor: accent }} />
                </div>
                {item.description && <p className="budget-timeline-desc">{item.description}</p>}
              </article>
            </li>
          )
        })}
      </ol>
    </div>
  )
}

