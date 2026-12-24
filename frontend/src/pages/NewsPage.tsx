import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { useParams } from 'react-router-dom'

import { newsApi } from '@/api/endpoints'
import { NewsRow } from '@/components/NewsRow'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { newsWhen } from '@/lib/news'
import type { NewsItem } from '@/types'

type Filter = 'all' | 'club' | 'world'

const FILTERS: { value: Filter; label: string }[] = [
  { value: 'all', label: 'Hamısı' },
  { value: 'club', label: 'Klubum' },
  { value: 'world', label: 'Futbol dünyası' },
]

/**
 * What the weeks have brought: injuries, bids, deals, the board's mood and
 * the trophies handed out. Opening the page reads the feed; the items stay
 * marked as new until the manager leaves, so he can still see which they were.
 */
export function NewsPage() {
  const { seasonId = '' } = useParams()
  const queryClient = useQueryClient()
  const [filter, setFilter] = useState<Filter>('all')

  const feed = useQuery({
    queryKey: ['news', seasonId],
    queryFn: () => newsApi.get(seasonId, 100),
  })

  const markRead = useMutation({
    mutationFn: () => newsApi.markRead(seasonId),
    // Only the badge is refreshed: the page keeps showing what was new.
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['news-unread', seasonId] }),
  })

  const unread = feed.data?.unread ?? 0
  const { mutate } = markRead
  useEffect(() => {
    if (unread > 0) mutate()
  }, [unread, mutate])

  if (feed.isPending) {
    return (
      <Shell>
        <Spinner />
      </Shell>
    )
  }

  if (feed.isError) {
    return (
      <Shell>
        <ErrorNote error={feed.error} />
      </Shell>
    )
  }

  const items = feed.data.items.filter(
    (item) => filter === 'all' || (filter === 'club') === item.aboutMyClub,
  )

  return (
    <Shell>
      <div className="mb-5 flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="page-title">Xəbərlər</h1>
          <p className="mt-1 text-sm text-muted">
            Hər həftə klubunuzda və futbol dünyasında baş verənlər.
          </p>
        </div>
        <div className="flex gap-1 rounded-lg border border-line bg-panel p-1">
          {FILTERS.map((option) => (
            <button
              key={option.value}
              type="button"
              onClick={() => setFilter(option.value)}
              className={`rounded-md px-3 py-1.5 text-xs font-medium ${
                filter === option.value ? 'bg-chalk text-[#0a0e13]' : 'text-muted hover:text-ink'
              }`}
            >
              {option.label}
            </button>
          ))}
        </div>
      </div>

      {items.length === 0 ? (
        <EmptyNote>Hələ xəbər yoxdur. Həftəni oynadıqca burada görünəcək.</EmptyNote>
      ) : (
        <div className="space-y-4">
          {groupByWeek(items).map(([when, group]) => (
            <section key={when} className="glass-card">
              <h2 className="mb-1 text-xs font-semibold tracking-wide text-muted uppercase">{when}</h2>
              <div className="divide-y divide-line/60">
                {group.map((item) => (
                  <NewsRow key={item.id} item={item} seasonId={seasonId} />
                ))}
              </div>
            </section>
          ))}
        </div>
      )}
    </Shell>
  )
}

/** The feed in its weeks, newest first, as the API already orders it. */
function groupByWeek(items: NewsItem[]): [string, NewsItem[]][] {
  const groups = new Map<string, NewsItem[]>()
  for (const item of items) {
    const when = newsWhen(item)
    groups.set(when, [...(groups.get(when) ?? []), item])
  }
  return [...groups.entries()]
}
