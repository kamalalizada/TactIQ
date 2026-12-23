import { useQuery } from '@tanstack/react-query'

import { competitionApi } from '@/api/endpoints'
import { ErrorNote, Spinner } from '@/components/States'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { CupRound, type CompetitionSummary, type Match } from '@/types'

/**
 * A second division's promotion play-off, once it is drawn: the semi-finals
 * and the final, each a single match, with its winner going up.
 */
export function PlayoffCard({ playoff, userTeamId }: { playoff: CompetitionSummary; userTeamId?: string | null }) {
  const fixtures = useQuery({
    queryKey: ['fixtures', playoff.id, 'all'],
    queryFn: () => competitionApi.fixtures(playoff.id),
  })

  const semis = fixtures.data?.filter((m) => m.round === CupRound.SemiFinal) ?? []
  const final = fixtures.data?.find((m) => m.round === CupRound.Final)

  return (
    <section className="glass-card mt-4 p-4">
      <h3 className="mb-1 card-title">{playoff.name}</h3>
      <p className="mb-3 text-xs text-muted">
        3–6-cı yerlər tək oyunla oynayır; qalib yüksələn üçüncü klub olur.
        {playoff.winnerTeamName && (
          <span className="ml-1 font-semibold text-win">Qalib: {playoff.winnerTeamName}</span>
        )}
      </p>

      {fixtures.isPending && <Spinner />}
      {fixtures.isError && <ErrorNote error={fixtures.error} />}

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <div>
          <p className="mb-1.5 text-[0.7rem] font-semibold text-muted uppercase">1/2 final · {semis[0]?.weekNumber}-ci həftə</p>
          <div className="space-y-2">
            {semis.map((m) => (
              <Tie key={m.id} match={m} userTeamId={userTeamId} />
            ))}
          </div>
        </div>
        <div>
          <p className="mb-1.5 text-[0.7rem] font-semibold text-muted uppercase">Final</p>
          {final ? (
            <Tie match={final} userTeamId={userTeamId} />
          ) : (
            <p className="rounded-md border border-dashed border-line p-3 text-center text-xs text-muted">
              Yarımfinallardan sonra
            </p>
          )}
        </div>
      </div>
    </section>
  )
}

function Tie({ match, userTeamId }: { match: Match; userTeamId?: string | null }) {
  const penalties = match.homePenalties !== null && match.awayPenalties !== null
  const sides = [
    { id: match.homeTeamId, name: match.homeTeamName, logo: match.homeTeamLogoUrl, goals: match.homeGoals, pens: match.homePenalties },
    { id: match.awayTeamId, name: match.awayTeamName, logo: match.awayTeamLogoUrl, goals: match.awayGoals, pens: match.awayPenalties },
  ]

  return (
    <div className="rounded-md border border-line bg-panel/60 px-3 py-2 text-sm">
      {sides.map((side) => (
        <div key={side.id} className="flex items-center gap-2 py-0.5">
          <TeamCrest name={side.name} logoUrl={side.logo} size="xs" />
          <span className={`flex-1 truncate ${side.id === userTeamId ? 'font-semibold text-accent' : ''}`}>{side.name}</span>
          <span className="w-10 text-right font-semibold tabular-nums">
            {match.isPlayed ? side.goals : '–'}
            {penalties && <span className="ml-1 text-xs text-muted">({side.pens})</span>}
          </span>
        </div>
      ))}
    </div>
  )
}
