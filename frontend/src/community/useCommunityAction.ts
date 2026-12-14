import { useUiText } from '../locales/ui'
import { useState } from 'react'

export function useCommunityAction() {
  const t = useUiText()
  const [busy, setBusy] = useState(false)
  const [notice, setNotice] = useState('')
  async function run(work: () => Promise<unknown>, refresh: () => void) {
    setBusy(true); setNotice('')
    try { await work(); setNotice(t("Saved. The latest information is shown below.")); refresh(); return true }
    catch (failure) { setNotice((failure as Error).message); refresh(); return false }
    finally { setBusy(false) }
  }
  return { busy, notice, run }
}
