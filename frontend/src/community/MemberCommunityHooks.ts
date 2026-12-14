import { useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'

export function useMemberList(statuses: Record<string, string>) {
  const [params, setParams] = useSearchParams()
  const candidate = Number(params.get('page') || 1)
  const page = Number.isInteger(candidate) && candidate > 0 && candidate <= 1000000 ? candidate : 1
  const search = (params.get('search') || '').slice(0, 100)
  const status = Object.hasOwn(statuses, params.get('status') || '') ? params.get('status')! : ''
  function update(values: Record<string, string>) {
    setParams(previous => {
      const next = new URLSearchParams(previous)
      Object.entries(values).forEach(([name, value]) => { if (value) next.set(name, value); else next.delete(name) })
      return next
    })
  }
  return { page, search, status, params, update,
    query: new URLSearchParams({ page: String(page), pageSize: '12', search, status }).toString(),
    apply: (search: string, status: string) => update({ search: search.trim(), status, page: '' }),
    clear: () => update({ search: '', status: '', page: '' }),
    setPage: (page: number) => update({ page: page === 1 ? '' : String(page) }) }
}


export function useMemberAction() {
  const lock = useRef(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  async function run(work: () => Promise<unknown>, refresh: () => void, message: string) {
    if (lock.current) return false
    lock.current = true; setBusy(true); setError(''); setNotice('')
    try { await work(); setNotice(message); refresh(); return true }
    catch (failure) { setError((failure as Error).message); refresh(); return false }
    finally { lock.current = false; setBusy(false) }
  }
  return { busy, error, notice, run }
}
