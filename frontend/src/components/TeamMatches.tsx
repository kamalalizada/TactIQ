import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'

import { seasonApi } from '@/api/endpoints'
import { ErrorNote, Spinner } from '@/components/States'
import { TeamCrest } from '@/components/ui/TeamCrest'
import type { Match } from '@/types'

/** A club's season in every competition: results so far, then what is still to come. */
export function TeamMatches({ seasonId, teamId }: { seasonId: string; teamId: string }) {
  const matches = useQuery({
    queryKey: ['team-matches', seasonId, teamId],
    queryFn: () => seasonApi.teamMatches(seasonId, teamId),
  })

  if (matches.isPending) return <Spinner />
  if (matches.isError) return <ErrorNote error={matches.error} />
  if (matches.data.length === 0) return null

  const played = matches.data.filter((m) => m.isPlayed)
  const coming = matches.data.filter((m) => !m.isPlayed)

  return (
    <section className="mb-8 grid grid-cols-1 gap-4 lg:grid-cols-2">
      <div className="glass-card">
        <h3 className="mb-2 card-title">
          Nəticələr <span className="text-muted/70">({played.length})</span>
        </h3>
        {played.length === 0 ? (
          <p className="text-sm text-muted">Bu mövsüm hələ matç oynamayıb.</p>
        ) : (
          <MatchRows seasonId={seasonId} teamId={teamId} matches={[...played].reverse()} />
        )}
      </div>
      <div className="glass-card">
        <h3 className="mb-2 card-title">
          Qarşıdakı matçlar <span className="text-muted/70">({coming.length})</span>
        </h3>
        {coming.length === 0 ? (
          <p className="text-sm text-muted">Bu mövsüm üçün matç qalmayıb.</p>
        ) : (
          <MatchRows seasonId={seasonId} teamId={teamId} matches={coming} />
        )}
      </div>
    </section>
  )
}

function MatchRows({ seasonId, teamId, matches }: { seasonId: string; teamId: string; matches: Match[] }) {
  return (
    <div className="scroll-list max-h-[22rem] overflow-y-auto">
      <table className="w-full text-sm">
        <tbody>
          {matches.map((m) => {
            const atHome = m.homeTeamId === teamId
            const opponent = atHome ? m.awayTeamName : m.homeTeamName
            const logo = atHome ? m.awayTeamLogoUrl : m.homeTeamLogoUrl
            const own = atHome ? m.homeGoals : m.awayGoals
            const theirs = atHome ? m.awayGoals : m.homeGoals
            const tone = own > theirs ? 'bg-win/90 text-bg' : own === theirs ? 'bg-draw/90 text-bg' : 'bg-loss/90 text-white'

            return (
              <tr key={m.id} className="border-t border-line/60 first:border-0">
                <td className="w-10 py-1.5 pr-2 text-xs text-muted tabular-nums">H{m.weekNumber}</td>
                <td className="max-w-32 truncate py-1.5 pr-2 text-xs text-muted">{m.competitionName}</td>
                <td className="py-1.5 pr-2">
                  <span className="flex items-center gap-1.5">
                    <span className="text-xs text-muted">{atHome ? 'ev' : 'səfər'}</span>
                    <TeamCrest name={opponent} logoUrl={logo} size="xs" />
                    <span className="truncate">{opponent}</span>
                  </span>
                </td>
                <td className="py-1.5 text-right">
                  {m.isPlayed ? (
                    <Link
                      to={`/seasons/${seasonId}/matches/${m.id}`}
                      className={`inline-block rounded px-1.5 text-xs font-bold tabular-nums ${tone}`}
                    >
                      {own}–{theirs}
                      {m.homePenalties !== null && m.awayPenalties !== null && (
                        <span className="font-normal">
                          {' '}
                          (p. {atHome ? m.homePenalties : m.awayPenalties}–{atHome ? m.awayPenalties : m.homePenalties})
                        </span>
                      )}
                    </Link>
                  ) : (
                    <span className="text-xs text-muted">–</span>
                  )}
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
