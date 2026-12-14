import { useContext, useEffect } from 'react'
import { useLocation } from 'react-router-dom'
import { MetadataContext } from './metadata'
import type { Metadata } from './metadata'

export function PageMetadata({ title, description, image, noindex }: Metadata) {
  const setMetadata = useContext(MetadataContext), location = useLocation()
  useEffect(() => { setMetadata(location.pathname + location.search, { title, description, image, noindex }) }, [setMetadata, location.pathname, location.search, title, description, image, noindex])
  return null
}
