import type { ReactNode } from 'react'

export function StatusBadge({ status, children }: { status: string; children: ReactNode }) {
  const tone = ['Paid', 'Approved', 'Resolved', 'Ongoing', 'Accepted', 'Published'].includes(status) ? 'success' : ['Pending', 'Open', 'Upcoming', 'InProgress', 'Submitted', 'Draft'].includes(status) ? 'warning' : ['Cancelled', 'Rejected', 'Closed'].includes(status) ? 'danger' : 'neutral'
  return <span className="account-status" data-tone={tone}><span aria-hidden="true" />{children}</span>
}
