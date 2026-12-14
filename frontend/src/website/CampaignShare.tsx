import { useUiText } from '../locales/ui'
import { useCallback, useEffect, useId, useRef, useState } from 'react'
import { Copy, Mail, Share2, X } from 'lucide-react'
import { gmailComposeUrl, publicShareUrl } from '../shared/sharing'
import type { ShareTarget } from '../shared/sharing'

export function CampaignShare({ slug, title }: ShareTarget) {
  const t = useUiText()
  const [open, setOpen] = useState(false)
  const [copying, setCopying] = useState(false)
  const [message, setMessage] = useState('')
  const root = useRef<HTMLDivElement>(null)
  const trigger = useRef<HTMLButtonElement>(null)
  const input = useRef<HTMLInputElement>(null)
  const attempt = useRef(0)
  const panelId = useId()
  const url = publicShareUrl(slug)
  const gmailUrl = gmailComposeUrl({ slug, title }, url)
  const heading = slug === undefined ? t("Share Give-AID") : t("Share Campaign")

  const close = useCallback((returnFocus = true) => {
    attempt.current += 1
    setOpen(false); setCopying(false); setMessage('')
    if (returnFocus) trigger.current?.focus({ preventScroll: true })
  }, [])

  useEffect(() => () => { attempt.current += 1 }, [])
  useEffect(() => {
    if (!open) return
    input.current?.focus({ preventScroll: true }); input.current?.select()
    const escape = (event: KeyboardEvent) => { if (event.key === 'Escape') { event.preventDefault(); close() } }
    const outside = (event: PointerEvent) => { if (event.target instanceof Node && !root.current?.contains(event.target)) close(false) }
    document.addEventListener('keydown', escape)
    document.addEventListener('pointerdown', outside)
    return () => { document.removeEventListener('keydown', escape); document.removeEventListener('pointerdown', outside) }
  }, [open, close])

  async function copyLink() {
    const current = ++attempt.current
    setCopying(true); setMessage('')
    let timer: ReturnType<typeof setTimeout> | undefined
    try {
      if (!navigator.clipboard?.writeText) throw new Error('Clipboard unavailable')
      // A stalled clipboard permission request must not block closing the panel or using the page.
      await Promise.race([
        navigator.clipboard.writeText(url),
        new Promise<never>((_, reject) => { timer = setTimeout(() => reject(new Error('Copy timed out')), 2500) }),
      ])
      if (attempt.current === current) setMessage(t("Link copied"))
    } catch {
      if (attempt.current === current) {
        setMessage(t("Could not copy automatically. Select and copy the link below."))
        input.current?.focus({ preventScroll: true }); input.current?.select()
      }
    } finally {
      clearTimeout(timer)
      if (attempt.current === current) setCopying(false)
    }
  }

  return <div lang="en-US" className="campaign-share" ref={root}>
    <button ref={trigger} type="button" className="button button-outline campaign-share-trigger" aria-expanded={open} aria-controls={open ? panelId : undefined} onClick={() => {
      if (open) close(); else { attempt.current += 1; setMessage(''); setOpen(true) }
    }}><Share2 aria-hidden="true" size={16} />{t(" Share")}</button>
    {open && <section id={panelId} className="campaign-share-panel" aria-label={heading}>
      <div className="campaign-share-heading"><h2>{heading}</h2><button type="button" className="campaign-share-close" aria-label={t("Close Sharing")} onClick={() => close()}><X size={18} aria-hidden="true" /></button></div>
      <p className="campaign-share-description">{title}</p>
      <a className="button button-primary" href={gmailUrl} target="_blank" rel="noopener noreferrer"><Mail size={16} aria-hidden="true" />{t("Invite via Gmail")}</a>
      <p>{t("Choose a recipient and select Send in Gmail.")}</p>
      <button type="button" className="button button-outline" disabled={copying} onClick={copyLink}><Copy size={16} aria-hidden="true" />{copying ? t("Copying…") : t("Copy Link")}</button>
      {message && <p role="status">{message}</p>}
      <label>{t("Public Link")}<input ref={input} readOnly value={url} onFocus={event => event.currentTarget.select()} /></label>
      <p>{t("If Gmail does not open, copy the link to share it.")}</p>
    </section>}
  </div>
}
