import { request } from '../api/request'
import type { PageResult } from '../shared/accounts'
import type { GalleryImage } from '../shared/community'
import type { Programme, ProgrammeUpdate } from '../shared/website'

export async function allGalleryPages<T>(path: string, signal?: AbortSignal): Promise<T[]> {
  const rows: T[] = []
  for (let page = 1; ; page++) {
    const result = await request<PageResult<T>>(`${path}${path.includes('?') ? '&' : '?'}page=${page}&pageSize=50`, { signal })
    rows.push(...result.items)
    if (!result.items.length || page * 50 >= result.totalCount) return rows
  }
}

export type GalleryArticle = { title: string; body: string; programme: Programme; publishedAtUtc?: string | null; update: boolean }

export async function galleryArticle(row?: GalleryImage, campaign?: Programme, signal?: AbortSignal): Promise<GalleryArticle> {
  if (!row && campaign) return { title: campaign.title, body: campaign.description, programme: campaign, update: false }
  if (!row) throw new Error('No related story has been published for this photo.')
  // Gallery returns an owner ID but no slug. Resolve through public APIs and verify
  // the ID; titles alone are not unique and must never select another article.
  const candidates = campaign ? [campaign] : await allGalleryPages<Programme>(`/api/programmes?search=${encodeURIComponent(row.programmeTitle.slice(0, 100))}`, signal)
  for (const candidate of candidates) {
    if (row.programmeId != null && candidate.id !== row.programmeId) continue
    if (row.programmeUpdateId != null) {
      const updates = await allGalleryPages<ProgrammeUpdate>(`/api/programmes/${encodeURIComponent(candidate.slug)}/updates`, signal)
      const update = updates.find(item => item.id === row.programmeUpdateId)
      if (!update) continue
      return { title: update.title, body: update.content, programme: candidate, publishedAtUtc: update.publishedAtUtc, update: true }
    }
    const programme = campaign || await request<Programme>(`/api/programmes/${encodeURIComponent(candidate.slug)}`, { signal })
    return { title: programme.title, body: programme.description, programme, update: false }
  }
  throw new Error('The related story is no longer public.')
}

export function orderedGallery(rows: GalleryImage[]) {
  return [...rows].sort((a, b) => a.displayOrder - b.displayOrder || a.id - b.id)
}
