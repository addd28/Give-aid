import { useCallback, useEffect, useState } from 'react'
import { useSession } from '../auth/session'
import { request } from './request'

export function useResource<T>(path: string | null, { keepPreviousData = false }: { keepPreviousData?: boolean } = {}) {
  const session = useSession()
  const [revision, setRevision] = useState(0)
  const retry = useCallback(() => setRevision(value => value + 1), [])
  const key = `${path}:${revision}:${session?.accessToken || ''}`
  const sourceKey = JSON.stringify([path, session?.accessToken || ''])
  const [result, setResult] = useState<{ key: string; sourceKey: string; data?: T; error?: string }>({ key: '', sourceKey: '' })
  useEffect(() => {
    if (path === null) return
    const controller = new AbortController()
    request<T>(path, { signal: controller.signal }).then(data => {
      if (!controller.signal.aborted) setResult({ key, sourceKey, data })
    }).catch((error: Error) => { if (!controller.signal.aborted) setResult(previous => ({ key, sourceKey, error: error.message,
      data: keepPreviousData && previous.sourceKey === sourceKey ? previous.data : undefined })) })
    return () => controller.abort()
  }, [key, path, sourceKey, keepPreviousData])
  // Refreshes may retain data, but changing the route or session must never reuse another resource.
  return { data: result.key === key || keepPreviousData && result.sourceKey === sourceKey ? result.data : undefined, error: result.key === key ? result.error : undefined,
    loading: path !== null && result.key !== key, retry }
}
