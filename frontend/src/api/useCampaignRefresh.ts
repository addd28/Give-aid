import { useEffect } from 'react'

// A signal only invalidates public data. The server remains the source of every total.
export function useCampaignRefresh(retry: () => void, programmeId?: number) {
  useEffect(() => {
    const paid = (event: Event) => {
      const id = (event as CustomEvent<{ programmeId: number }>).detail?.programmeId
      if (programmeId === undefined || id === programmeId) retry()
    }
    const visible = () => { if (document.visibilityState === 'visible') retry() }
    window.addEventListener('giveaid-donation-paid', paid)
    window.addEventListener('focus', retry)
    document.addEventListener('visibilitychange', visible)
    return () => { window.removeEventListener('giveaid-donation-paid', paid); window.removeEventListener('focus', retry); document.removeEventListener('visibilitychange', visible) }
  }, [retry, programmeId])
}
