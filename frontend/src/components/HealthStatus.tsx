import { useEffect, useState } from 'react'
import { getHealth } from '../api/client'
import type { HealthResponse } from '../shared/types'

type HealthState = { status: 'loading' } | { status: 'success'; data: HealthResponse } | { status: 'error'; message: string }

export function HealthStatus() {
  const [attempt, setAttempt] = useState(0)
  const [health, setHealth] = useState<HealthState>({ status: 'loading' })

  useEffect(() => {
    const controller = new AbortController()
    setHealth({ status: 'loading' })
    getHealth(controller.signal).then(
      data => { if (!controller.signal.aborted) setHealth({ status: 'success', data }) },
      error => {
        if (!controller.signal.aborted) setHealth({ status: 'error', message: error instanceof Error && !(error instanceof TypeError)
          ? error.message : "Could not reach the API. Check that it is running." })
      },
    )
    return () => controller.abort()
  }, [attempt])

  return (
    <section className={`health-card health-${health.status}`} aria-labelledby="health-title">
      <div className="health-symbol" aria-hidden="true">↗</div>
      <div className="health-copy">
        <p className="eyebrow">SYSTEM CONNECTION</p>
        <h2 id="health-title">{health.status === 'success' ? "Connection Status" : health.status === 'loading' ? "Checking the connection…" : "API Unavailable"}</h2>
        <div role={health.status === 'error' ? 'alert' : 'status'} aria-live="polite">
          {health.status === 'success' && <p><span className="status-dot" />{health.data.service} is online · Last checked {new Date(health.data.timestampUtc).toLocaleTimeString('en-US')}</p>}
          {health.status === 'loading' && <p>Waiting for a response from Give-AID.</p>}
          {health.status === 'error' && <p>{health.message}</p>}
        </div>
      </div>
      <button className="button button-outline" disabled={health.status === 'loading'} onClick={() => setAttempt(value => value + 1)}>
        {health.status === 'error' ? "Try Again" : "Check Again"} <span aria-hidden="true">↻</span>
      </button>
    </section>
  )
}
