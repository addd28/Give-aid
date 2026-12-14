import { createContext } from 'react'
import type { SiteSettings } from '../../shared/website'

export const SiteSettingsContext = createContext<SiteSettings | undefined>(undefined)
