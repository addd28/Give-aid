import { motion } from 'framer-motion'
import { ArrowUpRight, Compass, HeartHandshake, Sparkles, Sprout } from 'lucide-react'
import { AppLink as Link } from '../AppLink'
import { GIVING_STEPS } from '../../data/landingData'
import { SectionFrame } from './SectionFrame'

const STEP_META = [
  {
    tag: 'Discover',
    cta: 'Explore Campaigns',
    Icon: Compass,
    canvasBg: 'from-[#EDF4EE] via-[#F7F5EE] to-[#FDF9F2]',
    featured: false,
  },
  {
    tag: 'Contribute',
    cta: 'Start Giving',
    Icon: HeartHandshake,
    canvasBg: 'from-[#2A5649] via-[#356859] to-[#24473D]',
    featured: true,
  },
  {
    tag: 'Follow Progress',
    cta: 'View Moments',
    Icon: Sprout,
    canvasBg: 'from-[#F9ECE4] via-[#FAF4EC] to-[#EDF4EE]',
    featured: false,
  },
] as const

function StepArtwork({ index }: { index: number }) {
  if (index === 0) {
    return (
      <svg
        viewBox="0 0 320 176"
        fill="none"
        aria-hidden="true"
        className="h-full w-full transition-transform duration-500 ease-out group-hover:scale-[1.035]"
      >
        <defs>
          <linearGradient id="gj-leaf-1" x1="20" y1="20" x2="290" y2="160" gradientUnits="userSpaceOnUse">
            <stop stopColor="#DCE8DD" stopOpacity="0.95" />
            <stop offset="1" stopColor="#BBD2C1" stopOpacity="0.55" />
          </linearGradient>
          <linearGradient id="gj-sun-1" x1="220" y1="22" x2="276" y2="78" gradientUnits="userSpaceOnUse">
            <stop stopColor="#F2C4AC" />
            <stop offset="1" stopColor="#E7AA8D" />
          </linearGradient>
        </defs>

        {/* Soft botanical hills */}
        <path
          d="M-10 156C42 122 104 114 166 134C224 152 276 142 332 110V184H-10V156Z"
          fill="url(#gj-leaf-1)"
        />
        <circle cx="246" cy="48" r="24" fill="url(#gj-sun-1)" opacity="0.85" />
        <circle cx="246" cy="48" r="35" stroke="#E7AA8D" strokeWidth="1" strokeDasharray="3 5" opacity="0.7" />

        {/* Back layered editorial card */}
        <g transform="rotate(-6 142 94)">
          <rect x="78" y="42" width="118" height="84" rx="14" fill="#FFFDF9" stroke="#CFD9CE" strokeWidth="1.25" />
          <rect x="92" y="58" width="52" height="7" rx="3.5" fill="#DCE8DD" />
          <rect x="92" y="72" width="84" height="5" rx="2.5" fill="#EAECE6" />
          <rect x="92" y="83" width="68" height="5" rx="2.5" fill="#EAECE6" />
        </g>

        {/* Front cause spotlight card */}
        <g transform="rotate(2.5 166 96)">
          <rect x="106" y="46" width="128" height="90" rx="16" fill="#FFFDF9" stroke="#356859" strokeOpacity="0.22" strokeWidth="1.5" />
          <rect x="120" y="60" width="44" height="14" rx="7" fill="#DCE8DD" />
          <circle cx="131" cy="67" r="3" fill="#356859" />
          <rect x="138" y="65" width="20" height="4" rx="2" fill="#356859" opacity="0.65" />
          <rect x="120" y="84" width="94" height="7" rx="3.5" fill="#356859" opacity="0.85" />
          <rect x="120" y="98" width="76" height="5" rx="2.5" fill="#9BB1A6" opacity="0.65" />
          <rect x="120" y="114" width="98" height="6" rx="3" fill="#EDF3EE" />
          <rect x="120" y="114" width="66" height="6" rx="3" fill="#E7AA8D" />
        </g>

        {/* Floating botanical compass/lens */}
        <g className="transition-transform duration-500 ease-out group-hover:-translate-y-1">
          <circle cx="212" cy="112" r="24" fill="#356859" />
          <circle cx="212" cy="112" r="18" stroke="#FAF7F0" strokeOpacity="0.35" strokeWidth="1.2" />
          <path d="M212 99L217 110L225 112L214 117L212 125L207 114L199 112L210 107L212 99Z" fill="#E7AA8D" />
          <circle cx="212" cy="112" r="2.5" fill="#FAF7F0" />
        </g>

        {/* Delicate floating leaf */}
        <path
          d="M58 92C58 74 72 62 90 62C90 80 76 92 58 92Z"
          fill="#356859"
          opacity="0.18"
        />
        <path d="M58 92C68 82 78 73 88 64" stroke="#356859" strokeOpacity="0.35" strokeWidth="1.2" strokeLinecap="round" />
      </svg>
    )
  }

  if (index === 1) {
    return (
      <svg
        viewBox="0 0 320 176"
        fill="none"
        aria-hidden="true"
        className="h-full w-full transition-transform duration-500 ease-out group-hover:scale-[1.035]"
      >
        <defs>
          <radialGradient id="gj-glow-2" cx="0" cy="0" r="1" gradientUnits="userSpaceOnUse" gradientTransform="translate(160 88) rotate(90) scale(74 112)">
            <stop stopColor="#E7AA8D" stopOpacity="0.36" />
            <stop offset="1" stopColor="#E7AA8D" stopOpacity="0" />
          </radialGradient>
          <linearGradient id="gj-heart-2" x1="136" y1="54" x2="188" y2="112" gradientUnits="userSpaceOnUse">
            <stop stopColor="#F5CBB5" />
            <stop offset="1" stopColor="#E7AA8D" />
          </linearGradient>
        </defs>

        <rect width="320" height="176" fill="url(#gj-glow-2)" />

        {/* Concentric generosity ripples */}
        <circle cx="160" cy="86" r="64" stroke="#FAF7F0" strokeOpacity="0.14" strokeWidth="1.2" />
        <circle cx="160" cy="86" r="46" stroke="#FAF7F0" strokeOpacity="0.22" strokeWidth="1.2" strokeDasharray="4 6" />
        <circle cx="160" cy="86" r="30" fill="#FAF7F0" fillOpacity="0.1" />

        {/* Organic cradling ribbon arcs */}
        <path
          d="M72 134C98 112 128 110 160 124C192 110 222 112 248 134"
          stroke="#DCE8DD"
          strokeOpacity="0.55"
          strokeWidth="2.4"
          strokeLinecap="round"
        />
        <path
          d="M92 146C116 128 138 128 160 138C182 128 204 128 228 146"
          stroke="#E7AA8D"
          strokeOpacity="0.6"
          strokeWidth="1.6"
          strokeLinecap="round"
        />

        {/* Floating warm terracotta heart */}
        <g className="transition-transform duration-500 ease-out group-hover:-translate-y-1.5">
          <path
            d="M160 109C160 109 131 91.5 131 72.5C131 62.8 138.6 55.5 147.8 55.5C153.3 55.5 157.8 58.3 160 62.3C162.2 58.3 166.7 55.5 172.2 55.5C181.4 55.5 189 62.8 189 72.5C189 91.5 160 109 160 109Z"
            fill="url(#gj-heart-2)"
          />
          <path
            d="M144 71C144 66.5 147.3 63.5 151.2 63.5"
            stroke="#FFFDF9"
            strokeOpacity="0.65"
            strokeWidth="2.2"
            strokeLinecap="round"
          />
        </g>

        {/* Botanical side accents & sparkles */}
        <path d="M84 74C84 61 95 52 108 52C108 65 97 74 84 74Z" fill="#DCE8DD" opacity="0.22" />
        <path d="M236 74C236 61 225 52 212 52C212 65 223 74 236 74Z" fill="#DCE8DD" opacity="0.22" />
        <path d="M226 42L228.5 47.5L234 50L228.5 52.5L226 58L223.5 52.5L218 50L223.5 47.5L226 42Z" fill="#F5CBB5" opacity="0.85" />
        <circle cx="96" cy="100" r="3" fill="#E7AA8D" opacity="0.75" />
        <circle cx="228" cy="102" r="2.5" fill="#FAF7F0" opacity="0.55" />
      </svg>
    )
  }

  return (
    <svg
      viewBox="0 0 320 176"
      fill="none"
      aria-hidden="true"
      className="h-full w-full transition-transform duration-500 ease-out group-hover:scale-[1.035]"
    >
      <defs>
        <linearGradient id="gj-hill-3" x1="10" y1="110" x2="310" y2="176" gradientUnits="userSpaceOnUse">
          <stop stopColor="#E7AA8D" stopOpacity="0.24" />
          <stop offset="1" stopColor="#DCE8DD" stopOpacity="0.7" />
        </linearGradient>
        <linearGradient id="gj-path-3" x1="48" y1="134" x2="254" y2="48" gradientUnits="userSpaceOnUse">
          <stop stopColor="#E7AA8D" />
          <stop offset="1" stopColor="#356859" />
        </linearGradient>
      </defs>

      {/* Sunrise horizon arc */}
      <circle cx="248" cy="64" r="38" fill="#E7AA8D" opacity="0.22" />
      <path d="M-8 144C62 118 124 148 192 126C244 110 286 112 328 130V182H-8V144Z" fill="url(#gj-hill-3)" />

      {/* Open community journal card */}
      <rect x="66" y="42" width="188" height="96" rx="18" fill="#FFFDF9" stroke="#356859" strokeOpacity="0.16" strokeWidth="1.4" />
      <line x1="88" y1="118" x2="232" y2="118" stroke="#E5E9E2" strokeWidth="1.2" />
      <line x1="88" y1="92" x2="232" y2="92" stroke="#EDF0EA" strokeWidth="1.1" strokeDasharray="3 4" />
      <line x1="88" y1="66" x2="232" y2="66" stroke="#EDF0EA" strokeWidth="1.1" strokeDasharray="3 4" />

      {/* Ascending milestone curve */}
      <path
        d="M88 114C116 112 126 94 156 90C186 86 202 64 232 58"
        stroke="url(#gj-path-3)"
        strokeWidth="3.2"
        strokeLinecap="round"
      />

      {/* Milestone nodes */}
      <circle cx="88" cy="114" r="5.5" fill="#FFFDF9" stroke="#E7AA8D" strokeWidth="2.5" />
      <circle cx="156" cy="90" r="6" fill="#FFFDF9" stroke="#89A48F" strokeWidth="2.5" />
      <g className="transition-transform duration-500 ease-out group-hover:-translate-y-1">
        <circle cx="232" cy="58" r="11" fill="#356859" fillOpacity="0.14" />
        <circle cx="232" cy="58" r="6.5" fill="#356859" />
        <circle cx="232" cy="58" r="2.5" fill="#FAF7F0" />
      </g>

      {/* Growing botanical sprout from peak */}
      <path d="M232 52C232 37 244 26 260 26C260 41 248 52 232 52Z" fill="#356859" opacity="0.82" />
      <path d="M232 52C232 40 222 31 209 31C209 43 219 52 232 52Z" fill="#E7AA8D" opacity="0.9" />
      <circle cx="104" cy="64" r="4" fill="#DCE8DD" />
      <rect x="114" y="61" width="44" height="5" rx="2.5" fill="#DCE8DD" />
    </svg>
  )
}

export function GivingJourneySection() {
  return (
    <SectionFrame id="giving-journey">
      {/* Editorial header */}
      <div className="mx-auto max-w-[780px] text-center">
        <span className="inline-flex items-center gap-2 rounded-full border border-[var(--border-subtle)] bg-[var(--surface-card)] px-3.5 py-1.5 font-mono-ticker text-[11px] font-semibold uppercase tracking-[0.14em] text-[var(--heading)] shadow-[0_2px_10px_rgba(34,54,47,0.04)]">
          <Sparkles className="size-3.5 text-[var(--accent)]" aria-hidden="true" />
          How Giving Works
        </span>

        <h2 className="headline-l mt-4 text-balance text-[var(--heading)]">
          From a caring thought to a{' '}
          <span className="relative inline-block">
            <span className="relative z-10">shared commitment.</span>
            <span
              aria-hidden="true"
              className="absolute inset-x-0 bottom-1 -z-0 h-3 rounded-full bg-[var(--accent)]/35 sm:bottom-1.5 sm:h-3.5"
            />
          </span>
        </h2>

        <p className="body-m mx-auto mt-4 max-w-[540px] text-[var(--text-muted)]">
          A clear path to supporting communities and following their progress.
        </p>
      </div>

      {/* Artistic journey stage */}
      <div className="relative mt-11 overflow-hidden rounded-[28px] border border-[var(--border-subtle)] bg-[var(--surface-card)]/75 p-5 shadow-[0_18px_50px_rgba(34,54,47,0.06)] sm:p-8 lg:p-12">
        {/* Soft atmospheric botanical washes */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -top-24 -left-24 h-72 w-72 rounded-full bg-[radial-gradient(circle,rgba(220,232,221,0.75)_0%,transparent_70%)]"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -right-20 -bottom-24 h-80 w-80 rounded-full bg-[radial-gradient(circle,rgba(231,170,141,0.28)_0%,transparent_70%)]"
        />

        {/* Flowing desktop journey ribbon connecting 01 → 02 → 03 */}
        <div aria-hidden="true" className="pointer-events-none relative mb-7 hidden items-center justify-between px-[16%] md:flex">
          <svg
            viewBox="0 0 800 36"
            fill="none"
            className="absolute inset-x-[17%] top-1/2 h-9 w-[66%] -translate-y-1/2"
            preserveAspectRatio="none"
          >
            <path
              d="M4 18C136 2 264 34 400 18C536 2 664 34 796 18"
              stroke="#356859"
              strokeOpacity="0.24"
              strokeWidth="1.75"
              strokeDasharray="5 6"
              strokeLinecap="round"
            />
          </svg>

          {STEP_META.map((meta, index) => (
            <div
              key={meta.tag}
              className={`relative z-10 inline-flex items-center gap-2 rounded-full border px-3.5 py-1.5 font-mono-ticker text-[11px] font-semibold uppercase tracking-[0.12em] shadow-xs ${
                meta.featured
                  ? 'border-[var(--action-primary)] bg-[var(--action-primary)] text-[var(--text-inverse)]'
                  : 'border-[var(--border-subtle)] bg-[var(--surface-card)] text-[var(--heading)]'
              }`}
            >
              <span>0{index + 1}</span>
              <span className="opacity-45">·</span>
              <span>{meta.tag}</span>
            </div>
          ))}
        </div>

        {/* 3 Visual Story Cards */}
        <ol className="relative z-10 grid gap-6 md:grid-cols-3 lg:gap-7">
          {GIVING_STEPS.map((step, index) => {
            const meta = STEP_META[index] ?? STEP_META[0]
            const StepIcon = meta.Icon

            return (
              <motion.li
                key={step.title}
                initial={{ opacity: 0, y: 18 }}
                whileInView={{ opacity: 1, y: 0 }}
                viewport={{ once: true, amount: 0.15 }}
                transition={{ duration: 0.45, delay: index * 0.08, ease: [0.22, 1, 0.36, 1] }}
                className="flex"
              >
                <article
                  className={`group relative flex w-full flex-col overflow-hidden rounded-[22px] border transition-all duration-300 hover:-translate-y-1.5 ${
                    meta.featured
                      ? 'border-[var(--action-primary)]/28 bg-[var(--surface-card)] shadow-[0_14px_34px_rgba(53,104,89,0.12)] hover:shadow-[0_20px_44px_rgba(53,104,89,0.18)]'
                      : 'border-[var(--border-subtle)] bg-[var(--surface-card)] shadow-[0_6px_22px_rgba(34,54,47,0.05)] hover:border-[var(--action-primary)]/30 hover:shadow-[0_16px_36px_rgba(34,54,47,0.1)]'
                  }`}
                >
                  {/* Illustrated Artwork Stage */}
                  <div className={`relative h-44 overflow-hidden bg-gradient-to-br ${meta.canvasBg}`}>
                    {/* Oversized watermark numeral */}
                    <span
                      aria-hidden="true"
                      className={`pointer-events-none absolute top-3 left-4 select-none font-mono-ticker text-3xl font-semibold tracking-tight ${
                        meta.featured ? 'text-[var(--text-inverse)]/22' : 'text-[var(--heading)]/14'
                      }`}
                    >
                      0{index + 1}
                    </span>

                    <StepArtwork index={index} />
                  </div>

                  {/* Overlapping Editorial Medallion */}
                  <div className="relative flex flex-1 flex-col px-6 pt-8 pb-6 sm:px-7">
                    <div className="absolute -top-5 left-6 flex items-center gap-2 sm:left-7">
                      <span
                        className={`inline-flex size-10 items-center justify-center rounded-xl border shadow-sm transition-transform duration-300 group-hover:scale-105 ${
                          meta.featured
                            ? 'border-[var(--accent)]/40 bg-[var(--accent)] text-[var(--on-accent)]'
                            : 'border-[var(--border-subtle)] bg-[var(--surface-card)] text-[var(--heading)]'
                        }`}
                      >
                        <StepIcon className="size-4.5" aria-hidden="true" />
                      </span>
                      <span className="rounded-full border border-[var(--border-subtle)] bg-[var(--surface-card)] px-2.5 py-0.5 font-mono-ticker text-[11px] font-semibold uppercase tracking-[0.1em] text-[var(--text-muted)] shadow-2xs md:hidden">
                        0{index + 1} · {meta.tag}
                      </span>
                    </div>

                    <h3 className="headline-xs text-[var(--heading)] transition-colors group-hover:text-[var(--action-primary)]">
                      {step.title}
                    </h3>

                    <p className="body-m mt-2.5 flex-1 leading-relaxed text-[var(--text-muted)]">
                      {step.description}
                    </p>

                    <div className="mt-6 flex items-center justify-between border-t border-[var(--border-subtle)]/75 pt-4">
                      <Link
                        className="inline-flex items-center gap-1.5 text-sm font-semibold text-[var(--heading)] no-underline transition-colors hover:text-[var(--action-primary)]"
                        to={step.href}
                      >
                        <span>{meta.cta}</span>
                        <ArrowUpRight
                          className="size-4 transition-transform duration-200 group-hover:translate-x-0.5 group-hover:-translate-y-0.5"
                          aria-hidden="true"
                        />
                      </Link>
                      <span className="font-mono-ticker text-[11px] text-[var(--text-muted)]/75">
                        STEP 0{index + 1}
                      </span>
                    </div>
                  </div>
                </article>
              </motion.li>
            )
          })}
        </ol>
      </div>
    </SectionFrame>
  )
}
