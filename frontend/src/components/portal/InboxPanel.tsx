import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'

import { newsApi } from '@/api/endpoints'
import { NEWS_STYLE, newsLink, newsWhen } from '@/lib/news'
import type { NewsItem } from '@/types'

/**
 * The manager's inbox down the left of the portal: the news feed grouped by
 * the week it came in, newest first, with the unread ones marked. It reads
 * the same query as the news page, so marking read there clears it here.
 */
export function InboxPanel({ seasonId }: { seasonId: string }) {
  const [unreadOnly, setUnreadOnly] = useState(false)

  const feed = useQuery({
    queryKey: ['news', seasonId],
    queryFn: () => newsApi.get(seasonId, 100),
  })

  const items = (feed.data?.items ?? []).filter((item) => !unreadOnly || !item.isRead)
  const unread = feed.data?.unread ?? 0

  const groups: { when: string; items: NewsItem[] }[] = []
  for (const item of items) {
    const when = newsWhen(item)
    const last = groups[groups.length - 1]
    if (last && last.when === when) last.items.push(item)
    else groups.push({ when, items: [item] })
  }

  return (
    <section className="flex min-h-0 flex-col">
      <header className="mb-3 flex items-center justify-between gap-3 border-b border-line/80 pb-3">
        <Link
          to={`/seasons/${seasonId}/news`}
          className="font-pitch text-[1.05rem] leading-none font-bold tracking-[0.04em] text-title uppercase transition-colors [font-stretch:70%] hover:text-accent"
        >
          Məktublar
        </Link>

        <div className="flex gap-0.5 font-mono text-[0.62rem] tracking-[0.08em] uppercase">
          <FilterButton active={!unreadOnly} onClick={() => setUnreadOnly(false)}>
            Hamısı
          </FilterButton>
          <FilterButton active={unreadOnly} onClick={() => setUnreadOnly(true)}>
            Oxunmamış ({unread})
          </FilterButton>
        </div>
      </header>

      <div className="scroll-list max-h-[26rem] min-h-0 flex-1">
        {feed.isPending && <p className="px-4 py-6 text-sm text-muted">Yüklənir…</p>}

        {!feed.isPending && groups.length === 0 && (
          <p className="px-4 py-6 text-sm text-muted">
            {unreadOnly ? 'Oxunmamış məktub yoxdur.' : 'Hələ məktub yoxdur.'}
          </p>
        )}

        {groups.map((group) => (
          <div key={group.when}>
            <p className="sticky top-0 z-[1] bg-bg py-1.5 font-mono text-[0.6rem] tracking-[0.14em] text-muted uppercase">
              {group.when}
            </p>
            {group.items.map((item) => (
              <InboxRow key={item.id} item={item} seasonId={seasonId} />
            ))}
          </div>
        ))}
      </div>
    </section>
  )
}

function FilterButton({
  active,
  onClick,
  children,
}: {
  active: boolean
  onClick: () => void
  children: React.ReactNode
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={`rounded-[3px] px-2 py-1 transition-colors ${
        active ? 'bg-white/[0.07] text-ink' : 'text-muted hover:text-ink'
      }`}
    >
      {children}
    </button>
  )
}

function InboxRow({ item, seasonId }: { item: NewsItem; seasonId: string }) {
  const style = NEWS_STYLE[item.kind]
  const to = newsLink(seasonId, item.kind)

  const body = (
    <div className="flex items-start gap-3">
      <span className="relative mt-0.5">
        {!item.isRead && (
          <span
            aria-label="Oxunmayıb"
            className="absolute top-1/2 -left-2.5 size-1.5 -translate-y-1/2 rounded-full bg-accent"
          />
        )}
        <span className={`flex size-8 shrink-0 items-center justify-center rounded-[4px] bg-raised text-[0.9rem] ${style.tone}`} aria-hidden>
          {style.icon}
        </span>
      </span>

      <div className="min-w-0 flex-1">
        <p className="font-mono text-[0.58rem] tracking-[0.12em] text-muted uppercase">{style.label}</p>
        <p
          className={`line-clamp-2 text-[0.85rem] leading-snug ${
            item.isRead ? 'text-ink/80' : 'font-semibold text-ink'
          }`}
        >
          {item.headline}
        </p>
      </div>
    </div>
  )

  const row = `block border-b border-line/50 py-3 pr-2 pl-3 transition-colors ${
    item.aboutMyClub ? 'bg-accent/[0.04]' : ''
  }`

  return to ? (
    <Link to={to} className={`${row} hover:bg-white/[0.035]`}>
      {body}
    </Link>
  ) : (
    <div className={row}>{body}</div>
  )
}
