import { useEffect, useState } from 'react'
import { apiBaseUrl } from '../api/client'
import { request } from '../api/request'
import type { GalleryImage } from '../shared/community'

export function GalleryPhoto({ row, admin }: { row: GalleryImage; admin: boolean }) {
  const [preview, setPreview] = useState<{ path: string; url?: string; error?: string } | null>(null)
  useEffect(() => {
    if (!admin) return
    const controller = new AbortController(); let objectUrl = ''
    request<Blob>(row.imageUrl, { signal: controller.signal }, 'blob').then(blob => {
      if (controller.signal.aborted) return
      objectUrl = URL.createObjectURL(blob); setPreview({ path: row.imageUrl, url: objectUrl })
    }).catch((failure: Error) => { if (!controller.signal.aborted) setPreview({ path: row.imageUrl, error: failure.message }) })
    return () => { controller.abort(); if (objectUrl) URL.revokeObjectURL(objectUrl) }
  }, [admin, row.imageUrl])
  const src = admin ? (preview?.path === row.imageUrl ? preview.url : undefined) : apiBaseUrl + row.imageUrl
  return src ? <img src={src} alt={row.caption || row.updateTitle || row.programmeTitle} loading="lazy" /> : <p className="data-message">{preview?.error || "Loading image…"}</p>
}
