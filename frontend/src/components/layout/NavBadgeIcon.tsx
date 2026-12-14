import { CalendarDays, Heart, HandHeart, Users, BookOpen, Images, Building2 } from 'lucide-react'
import type { NavRichItem } from '../../data/navigationData'
const icons = { campaign: Heart, donate: HandHeart, directory: Building2, events: CalendarDays, updates: Images, reports: BookOpen, community: Users }
export function NavBadgeIcon({ type }: { type: NavRichItem['badgeType'] }) {
  const Icon = icons[type]
  return <span aria-hidden="true" className="flex size-9 shrink-0 items-center justify-center rounded-lg border border-[var(--border-subtle)] bg-[var(--accent)]"><Icon className="size-5" /></span>
}
