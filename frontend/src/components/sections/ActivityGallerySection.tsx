import { Link } from 'react-router-dom'
import { useResource } from '../../api/useResource'
import { DataState } from '../DataStates'
import { PublicGalleryGrid } from '../../community/PublicGallery'
import type { GalleryImage } from '../../shared/community'
import type { PageResult } from '../../shared/accounts'
import { SectionFrame } from './SectionFrame'
export function ActivityGallerySection() {
  const result = useResource<PageResult<GalleryImage>>('/api/gallery?pageSize=6')
  return <SectionFrame id="activity-gallery"><div className="section-heading"><div><p className="eyebrow">MOMENTS FROM OUR COMMUNITY</p><h2 className="headline-l mt-3">See the work. Share the journey.</h2></div><Link className="button" to="/gallery">View Activity Gallery</Link></div><DataState {...result} english />{result.data && <>{!result.data.items.length && <p className="data-message">No activity photos have been published yet.</p>}<PublicGalleryGrid items={result.data.items} /></>}</SectionFrame>
}
