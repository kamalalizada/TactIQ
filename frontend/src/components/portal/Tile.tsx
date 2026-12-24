import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'

import { Icon } from '@/components/ui/Icon'

/**
 * One section of the portal. It is not a box: a heading in narrow capitals
 * with a hairline running out to the edge, then the content on the page's
 * own ground, so the dashboard reads as a laid-out page rather than a grid of
 * cards. The tactics board alone sits on turf.
 */
export function Tile({
  title,
  to,
  children,
  className = '',
  tone = 'plain',
}: {
  title: string
  /** The page the heading leads to. */
  to?: string
  children: ReactNode
  className?: string
  /** The board a formation is drawn on sits on dark turf. */
  tone?: 'plain' | 'pitch'
}) {
  const surface = tone === 'pitch' ? 'turf rounded-[6px] border border-win/15 p-4' : ''

  return (
    <section className={`min-w-0 ${surface} ${className}`}>
      <header className="section-head">
        {to ? (
          <Link to={to} className="group inline-flex items-center gap-1.5 transition-colors hover:text-accent">
            {title}
            <Icon
              name="chevron"
              size={13}
              className="text-muted transition-transform group-hover:translate-x-0.5 group-hover:text-accent"
            />
          </Link>
        ) : (
          <h3 className="font-[inherit]">{title}</h3>
        )}
      </header>
      {children}
    </section>
  )
}
