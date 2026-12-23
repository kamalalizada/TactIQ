import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router-dom'

import { careerApi } from '@/api/endpoints'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { KIND_LABEL, TROPHY_ICON } from '@/lib/history'
import { PositionBadge } from '@/components/ui/Badge'
import { CompetitionKind, type CompetitionHistory, type SeasonRecord } from '@/types'
import { countryName } from '@/lib/countries'

/**
 * The record books of a save: every league and cup it has finished, with the
 * champion and the top scorer of each year.
 */
export function HistoryPage() {
  const { seasonId = '' } = useParams()
  const [picked, setPicked] = useState<string | null>(null)

  const history = useQuery({
    queryKey: ['history', seasonId],
    queryFn: () => careerApi.history(seasonId),
  })

  if (history.isPending) {
    return (
      <Shell wide>
        <Spinner />
      </Shell>
    )
  }

  if (history.isError) {
    return (
      <Shell wide>
        <h2 className="page-title mb-6">Tarix</h2>
        <ErrorNote error={history.error} />
      </Shell>
    )
  }

  const competitions = history.data!.competitions
  // Open on the manager's own league: the one his club finished a year in.
  const own = competitions.find((c) => c.years.some((y) => y.userRank !== null))
  const current = competitions.find((c) => key(c) === picked) ?? own ?? competitions[0]

  return (
    <Shell wide>
      <header className="mb-5">
        <h2 className="page-title">Tarix</h2>
        <p className="mt-0.5 text-sm text-muted">Hər bitmiş mövsümün çempionu, bombardiri və mükafatları</p>
      </header>

      {competitions.length === 0 ? (
        <EmptyNote>
          Hələ bitmiş mövsüm yoxdur. İlk mövsüm bağlananda çempionlar və bombardirlər burada yazılacaq.
        </EmptyNote>
      ) : (
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-[16rem_1fr]">
          <nav className="glass-card h-fit p-2" aria-label="Turnirlər">
            <ul className="space-y-0.5">
              {competitions.map((competition) => (
                <li key={key(competition)}>
                  <button
                    type="button"
                    onClick={() => setPicked(key(competition))}
                    className={`flex w-full items-center gap-2 rounded-lg px-3 py-2 text-left text-sm transition-colors ${
                      competition === current ? 'bg-violet/20 text-ink' : 'text-muted hover:bg-white/5 hover:text-ink'
                    }`}
                  >
                    <span aria-hidden>{TROPHY_ICON[competition.kind]}</span>
                    <span className="min-w-0 flex-1 truncate">{competition.name}</span>
                    {competition.years.some((y) => y.userWon) && (
                      <span className="text-[0.65rem] font-semibold text-win">
                        {competition.years.filter((y) => y.userWon).length}×
                      </span>
                    )}
                  </button>
                </li>
              ))}
            </ul>
          </nav>

          <CompetitionCard competition={current} />
        </div>
      )}
    </Shell>
  )
}

function key(competition: CompetitionHistory) {
  return `${competition.kind}:${competition.country ?? ''}:${competition.name}`
}

function CompetitionCard({ competition }: { competition: CompetitionHistory }) {
  const league = competition.kind === CompetitionKind.League
  const lastEleven = competition.years
    .filter((y) => y.teamOfSeason && y.teamOfSeason.length > 0)
    .sort((a, b) => b.year - a.year)[0]

  return (
    <section className="glass-card">
      <div className="mb-3 flex items-baseline justify-between gap-3">
        <h3 className="card-title">{competition.name}</h3>
        <span className="text-[0.7rem] text-muted">
          {KIND_LABEL[competition.kind]}
          {competition.country && ` · ${countryName(competition.country)}`}
        </span>
      </div>

      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-[0.7rem] text-muted">
              <th className="py-1.5 pr-3 font-medium">Mövsüm</th>
              <th className="py-1.5 pr-3 font-medium">Çempion</th>
              <th className="py-1.5 pr-3 font-medium">Bombardir</th>
              <th className="py-1.5 pr-3 text-right font-medium">Qol</th>
              {league && <th className="py-1.5 pr-3 font-medium">Mövsümün oyunçusu</th>}
              {league && <th className="py-1.5 font-medium">Ən yaxşı gənc</th>}
            </tr>
          </thead>
          <tbody>
            {competition.years.map((year) => (
              <tr
                key={year.year}
                className={`border-t border-line ${year.userWon ? 'bg-win/10' : ''}`}
              >
                <td className="py-2 pr-3 text-muted">{year.year}</td>
                <td className={`py-2 pr-3 font-medium ${year.userWon ? 'text-win' : ''}`}>
                  {year.championTeamName ?? '—'}
                  {year.userWon && <span className="ml-1.5 text-[0.65rem]">(siz)</span>}
                </td>
                <td className="py-2 pr-3">
                  {year.topScorerName ? (
                    <>
                      {year.topScorerName}
                      <span className="ml-1.5 text-[0.7rem] text-muted">{year.topScorerTeamName}</span>
                    </>
                  ) : (
                    <span className="text-muted">—</span>
                  )}
                </td>
                <td className="py-2 pr-3 text-right font-semibold">{year.topScorerGoals ?? '—'}</td>
                {league && (
                  <td className="py-2 pr-3">
                    <Award name={year.playerOfSeasonName} team={year.playerOfSeasonTeamName} rating={year.playerOfSeasonRating} />
                  </td>
                )}
                {league && (
                  <td className="py-2">
                    <Award name={year.youngPlayerName} team={year.youngPlayerTeamName} rating={year.youngPlayerRating} />
                  </td>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {lastEleven && <TeamOfSeasonCard year={lastEleven} />}
    </section>
  )
}

/** The league's team of the season, by line from the back, as the last year picked it. */
function TeamOfSeasonCard({ year }: { year: SeasonRecord }) {
  const eleven = year.teamOfSeason ?? []

  return (
    <div className="mt-4 border-t border-line/60 pt-3">
      <h4 className="mb-2 text-sm font-semibold">Mövsümün 11-i · {year.year}. mövsüm</h4>
      <ul className="grid grid-cols-1 gap-1.5 sm:grid-cols-2">
        {eleven.map((p) => (
          <li key={`${p.name}-${p.teamName}`} className="flex items-center gap-2 text-sm">
            <PositionBadge position={p.position} />
            <span className="min-w-0 flex-1 truncate">
              {p.name}
              <span className="ml-1.5 text-[0.7rem] text-muted">{p.teamName}</span>
            </span>
            <span className="text-[0.7rem] font-semibold tabular-nums text-muted">{p.rating.toFixed(2)}</span>
          </li>
        ))}
      </ul>
      <p className="mt-2 text-[0.7rem] text-muted">
        Liqa matçlarının orta reytinqinə görə, 4-3-3; turların ən azı yarısında oynayanlar arasından.
      </p>
    </div>
  )
}

/** An award winner with his club and average rating, or a dash. */
function Award({ name, team, rating }: { name: string | null; team: string | null; rating: number | null }) {
  if (!name) return <span className="text-muted">—</span>

  return (
    <>
      {name}
      <span className="ml-1.5 text-[0.7rem] text-muted">
        {team} · {rating?.toFixed(2)}
      </span>
    </>
  )
}
