import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'

import { newsApi } from '@/api/endpoints'
import { NewsRow } from '@/components/NewsRow'

/** The latest few items of the feed, on the dashboard. */
export function NewsCard({ seasonId }: { seasonId: string }) {
  const feed = useQuery({
    queryKey: ['news', seasonId],
    queryFn: () => newsApi.get(seasonId, 100),
  })

  const latest = feed.data?.items.slice(0, 5) ?? []
  if (latest.length === 0) return null

  return (
    <section className="glass-card">
      <div className="mb-1 flex items-center justify-between gap-3">
        <h3 className="card-title">Son xəbərlər</h3>
        <Link to={`/seasons/${seasonId}/news`} className="text-xs text-accent hover:underline">
          Hamısı
        </Link>
      </div>
      <div className="divide-y divide-line/60">
        {latest.map((item) => (
          <NewsRow key={item.id} item={item} seasonId={seasonId} compact />
        ))}
      </div>
    </section>
  )
}
