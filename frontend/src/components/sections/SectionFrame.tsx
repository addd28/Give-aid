import type { ReactNode } from 'react'

export function SectionFrame({ id, children, className = '' }: { id?: string; children: ReactNode; className?: string }) {
  return <section id={id} className={`py-12 md:py-20 lg:py-24 ${className}`}><div className="mx-auto max-w-screen-2xl px-4 md:px-8 lg:px-10 xl:px-16">{children}</div></section>
}
