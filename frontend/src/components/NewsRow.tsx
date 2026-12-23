import { Link } from 'react-router-dom'

import { NEWS_STYLE, newsLink } from '@/lib/news'
import type { NewsItem } from '@/types'

/** One item of the feed: a mark for its kind, the headline and a line of detail. */
export function NewsRow({
  item,
  seasonId,
  compact,
}: {
  item: NewsItem
  seasonId: string
  compact?: boolean
}) {
  const style = NEWS_STYLE[item.kind]
  const to = newsLink(seasonId, item.kind)

  const content = (
    <div className="flex items-start gap-3">
      <span aria-hidden className={`mt-0.5 w-4 shrink-0 text-center ${style.tone}`}>
        {style.icon}
      </span>
      <div className="min-w-0 flex-1">
        <p className={`text-sm ${item.isRead ? 'text-ink/85' : 'font-semibold text-ink'}`}>
          {item.headline}
        </p>
        {item.body && !compact && <p className="mt-0.5 text-xs text-muted">{item.body}</p>}
      </div>
      {!item.isRead && (
        <span aria-label="Oxunmayıb" className="mt-1.5 size-1.5 shrink-0 rounded-full bg-violet" />
      )}
    </div>
  )

  return to ? (
    <Link to={to} className="-mx-2 block rounded-lg px-2 py-2 hover:bg-white/5">
      {content}
    </Link>
  ) : (
    <div className="py-2">{content}</div>
  )
}
