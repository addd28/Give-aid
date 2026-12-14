import { useUiText } from '../locales/ui'
import { useEffect, useRef, useState } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { X } from 'lucide-react'
import { CreateDonationPage } from './CreateDonation'
import { clearDonationDraft } from './donationDraft'
import { clearSandboxDrafts } from './sandboxDraft'

export function DonationModal() {
  const t = useUiText()
  const dialog = useRef<HTMLDialogElement>(null)
  const navigate = useNavigate()
  const location = useLocation()
  const [params] = useSearchParams()
  const campaign = params.get('programme')
  const [busy, setBusy] = useState(false)
  const [dirty, setDirty] = useState(false)
  const [confirmClose, setConfirmClose] = useState(false)
  const keepEditing = useRef<HTMLButtonElement>(null)
  const editingFocus = useRef<HTMLElement | null>(null)
  function dismiss() {
    if (busy || confirmClose) return
    if (dirty) { editingFocus.current = document.activeElement instanceof HTMLElement ? document.activeElement : null; setConfirmClose(true); return }
    close()
  }
  function close() {
    clearDonationDraft()
    clearSandboxDrafts()
    if (location.state?.donationBackground) navigate(-1)
    else navigate(campaign ? '/programmes/' + encodeURIComponent(campaign) : '/donate', { replace: true })
  }

  useEffect(() => {
    if (confirmClose) keepEditing.current?.focus()
    else if (editingFocus.current?.isConnected) { editingFocus.current.focus(); editingFocus.current = null }
  }, [confirmClose])
  useEffect(() => {
    if (!dirty) return
    const warn = (event: BeforeUnloadEvent) => { event.preventDefault(); event.returnValue = '' }
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [dirty])

  useEffect(() => {
    const element = dialog.current!
    const previousFocus = document.activeElement instanceof HTMLElement ? document.activeElement : null
    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    // Native dialogs contain keyboard focus and make the background inert.
    // The fallback keeps the form readable in environments without dialog APIs.
    if (typeof element.showModal === 'function') element.showModal()
    else element.setAttribute('open', '')
    return () => {
      document.body.style.overflow = overflow
      if (typeof element.close === 'function') element.close()
      else element.removeAttribute('open')
      if (previousFocus?.isConnected) previousFocus.focus({ preventScroll: true })
    }
  }, [])

  return <dialog ref={dialog} className="donation-dialog" lang="en-US" aria-label={t("Donate")} aria-modal="true"
    onCancel={event => { event.preventDefault(); if (confirmClose) setConfirmClose(false); else dismiss() }}
    onClick={event => {
      if (event.target !== event.currentTarget) return
      const bounds = event.currentTarget.getBoundingClientRect()
      if (event.clientX < bounds.left || event.clientX > bounds.right || event.clientY < bounds.top || event.clientY > bounds.bottom) dismiss()
    }}>
    <button type="button" className="donation-dialog-close" aria-label={t("Close Donation")} onClick={dismiss} disabled={busy || confirmClose}><X size={22} aria-hidden="true" /></button>
    {confirmClose && <div className="donation-discard" role="alertdialog" aria-modal="true" aria-labelledby="discard-title"><h2 id="discard-title">Discard your donation details?</h2><p>Your entered details will be cleared. Closing this form does not create or cancel a donation.</p><div className="form-actions"><button ref={keepEditing} type="button" className="button button-primary" onClick={() => setConfirmClose(false)}>Keep Editing</button><button type="button" className="button button-outline" onClick={close}>Discard Changes</button></div></div>}
    <div inert={confirmClose} aria-hidden={confirmClose || undefined}><CreateDonationPage onBusyChange={setBusy} onDirtyChange={setDirty} /></div>
  </dialog>
}
