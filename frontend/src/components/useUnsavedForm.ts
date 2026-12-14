import { useEffect, useRef, useState } from 'react'

export function useUnsavedForm() {
  const ref = useRef<HTMLFormElement>(null)
  const [dirty, setDirty] = useState(false)
  useEffect(() => {
    if (!dirty) return
    const message = "Discard unsaved changes and leave this page?"
    const unload = (event: BeforeUnloadEvent) => { event.preventDefault(); event.returnValue = '' }
    // Navigation API catches browser Back/Forward before the SPA history entry changes.
    const historyNavigation = (event: Event) => {
      if ((event as Event & { navigationType?: string }).navigationType === 'traverse' && event.cancelable && !window.confirm(message)) event.preventDefault()
    }
    const navigation = (window as Window & { navigation?: EventTarget }).navigation
    const navigate = (event: MouseEvent) => {
      const link = event.target instanceof Element ? event.target.closest<HTMLAnchorElement>('a[href]') : null
      if (!link || link.target === '_blank' || event.ctrlKey || event.metaKey || event.shiftKey || link.origin !== window.location.origin || link.pathname + link.search === window.location.pathname + window.location.search) return
      if (!window.confirm(message)) { event.preventDefault(); event.stopPropagation() }
    }
    window.addEventListener('beforeunload', unload)
    navigation?.addEventListener('navigate', historyNavigation)
    document.addEventListener('click', navigate, true)
    return () => { window.removeEventListener('beforeunload', unload); navigation?.removeEventListener('navigate', historyNavigation); document.removeEventListener('click', navigate, true) }
  }, [dirty])
  return { ref, onChange: () => setDirty(true), markSaved: () => setDirty(false) }
}
