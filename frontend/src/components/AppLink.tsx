import { Link, useLocation } from 'react-router-dom'
import type { LinkProps } from 'react-router-dom'

// Donation links retain the current page behind the route-based dialog.
export function AppLink({ to, state, ...props }: LinkProps) {
  const location = useLocation()
  const pathname = typeof to === 'string' ? to.split(/[?#]/)[0] : to.pathname
  const donation = pathname === '/donate/new' || pathname === '/user/donations/new'
  return <Link {...props} to={to} state={donation ? { ...state, donationBackground: location } : state} />
}
