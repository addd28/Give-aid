import { useUiText } from '../locales/ui'
import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { ArrowLeft, ArrowRight, ArrowUpRight, CalendarDays, ZoomIn } from 'lucide-react'
import { publicImageUrl } from '../api/client'
import type { GalleryImage } from '../shared/community'
import type { Programme } from '../shared/website'
import { dateTime } from '../shared/website'
import { GalleryModal } from './GalleryUi'
import { galleryArticle, orderedGallery } from './galleryData'
import type { GalleryArticle } from './galleryData'
import './gallery-public.css'

export type GalleryLightboxImage = { src: string; caption: string; row?: GalleryImage; campaign?: Programme }

export function PublicGalleryGrid({ items }: { items: GalleryImage[] }) {
  const t = useUiText()
  const [selected, setSelected] = useState<number | null>(null)
  const rows = orderedGallery(items)
  const images = rows.map(row => ({ src: publicImageUrl(row.imageUrl)!, caption: row.caption || row.updateTitle || row.programmeTitle, row }))
  return <><div className="public-gallery-grid">{rows.map((row, index) => <figure key={row.id} className="public-gallery-card">
    <button type="button" className="public-gallery-open" aria-label={(t("View photo and story: ") + (row.caption || row.updateTitle || row.programmeTitle))} onClick={() => setSelected(index)}>
      <img src={publicImageUrl(row.imageUrl)} alt={row.caption || row.updateTitle || row.programmeTitle} loading="lazy" referrerPolicy="no-referrer" /><span><ZoomIn size={18} aria-hidden="true" />{t(" View Photo and Story")}</span>
    </button><figcaption><p className="public-gallery-kind">{row.programmeUpdateId ? t("Activity Story") : t("Campaign Moment")}</p><h3><button type="button" onClick={() => setSelected(index)}>{row.updateTitle || row.programmeTitle}</button></h3>{row.caption && <p className="public-gallery-caption">{row.caption}</p>}</figcaption>
  </figure>)}</div>{selected !== null && <GalleryLightbox images={images} initial={selected} onClose={() => setSelected(null)} />}</>
}

export function GalleryLightbox({ images, initial, onClose }: { images: GalleryLightboxImage[]; initial: number; onClose: () => void }) {
  const t = useUiText()
  const [selected, setSelected] = useState(initial)
  const image = images[selected]
  if (!image) return null
  function move(delta: number) { setSelected(value => Math.max(0, Math.min(images.length - 1, value + delta))) }
  return <GalleryModal title={t("Photos and Stories")} busy={false} onClose={onClose} className="gallery-lightbox" onKeyDown={event => {
    if (event.key === 'ArrowRight' || event.key === 'ArrowLeft') { event.preventDefault(); move(event.key === 'ArrowRight' ? 1 : -1) }
  }}><div className="gallery-lightbox-layout"><div className="gallery-lightbox-media"><div className="gallery-lightbox-counter"><span>{t("Photo ")}{selected + 1} / {images.length}</span><div><button type="button" aria-label={t("Previous Photo")} disabled={selected === 0} onClick={() => move(-1)}><ArrowLeft size={18} /></button><button type="button" aria-label={t("Next Photo")} disabled={selected === images.length - 1} onClick={() => move(1)}><ArrowRight size={18} /></button></div></div>
    <LightboxPhoto key={image.src} image={image} /><p className="gallery-lightbox-caption">{image.caption}</p>
    {images.length > 1 && <div className="gallery-lightbox-thumbnails" aria-label={t("Choose a Photo")}>{images.map((item, index) => <button key={`${item.src}:${index}`} type="button" aria-label={(t("View Photo ") + (index + 1))} aria-pressed={selected === index} onClick={() => setSelected(index)}><img src={item.src} alt="" loading="lazy" /></button>)}</div>}
    </div><GalleryStory key={image.row?.id || image.src} image={image} onClose={onClose} /></div></GalleryModal>
}
function LightboxPhoto({ image }: { image: GalleryLightboxImage }) {
  const t = useUiText()
  const [failed, setFailed] = useState(false)
  return <div className="gallery-lightbox-photo">{failed ? <p role="status">{t("This photo could not be loaded. You can still read the accompanying story.")}</p> : <img src={image.src} alt={image.caption} onError={() => setFailed(true)} referrerPolicy="no-referrer" />}</div>
}
function GalleryStory({ image: { row, campaign }, onClose }: { image: GalleryLightboxImage; onClose: () => void }) {
  const t = useUiText()
  const [article, setArticle] = useState<GalleryArticle | null>(null)
  const [error, setError] = useState('')
  const [revision, setRevision] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    setArticle(null); setError('')
    galleryArticle(row, campaign, controller.signal).then(result => { if (!controller.signal.aborted) setArticle(result) })
      .catch((failure: Error) => { if (!controller.signal.aborted) setError(failure.message) })
    return () => controller.abort()
  }, [row, campaign, revision])
  return <article className="gallery-lightbox-story">{!article && !error && <p role="status" className="data-message">{t("Loading the related story…")}</p>}{error && <div role="alert" className="form-error"><p>{error}</p><button type="button" className="button" onClick={() => setRevision(value => value + 1)}>{t("Try Again")}</button></div>}
    {article && <><p className="eyebrow">{article.update ? t("CAMPAIGN UPDATE") : t("ABOUT THE CAMPAIGN")}</p><h3>{article.title}</h3><p className="gallery-story-programme">{article.programme.ngoName || article.programme.title}</p>{article.publishedAtUtc && <p className="gallery-story-date"><CalendarDays size={14} aria-hidden="true" /> {dateTime(article.publishedAtUtc)}</p>}<p className="gallery-story-content">{article.body}</p><Link className="button button-outline" to={`/programmes/${encodeURIComponent(article.programme.slug)}`} onClick={onClose}>{t("View Campaign ")}<ArrowUpRight size={16} aria-hidden="true" /></Link></>}
  </article>
}
