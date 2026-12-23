import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'

import { europeApi } from '@/api/endpoints'
import { Shell } from '@/components/Shell'
import { ErrorNote, Spinner } from '@/components/States'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { CupPage } from '@/pages/CupPage'
import {
  COMPETITION_LABELS,
  CompetitionKind,
  CupRound,
  CUP_ROUND_LABELS,
  type EuropeOverview,
  type EuropeTableRow,
  type Match,
} from '@/types'
import { Icon } from '@/components/ui/Icon'
import { countryName } from '@/lib/countries'

// The knockout rounds in the order they are played. The Conference League's
// smaller bracket has no last 16, so empty rounds are left out per competition.
const KNOCKOUT_ORDER: CupRound[] = [
  CupRound.KnockoutPlayoff,
  CupRound.RoundOf16,
  CupRound.QuarterFinal,
  CupRound.SemiFinal,
  CupRound.Final,
]

type View = 'table' | 'matchdays' | 'knockout'

export function EuropePage() {
  const { seasonId = '' } = useParams()
  const [picked, setPicked] = useState<CompetitionKind>(CompetitionKind.ChampionsLeague)
  const [view, setView] = useState<View>('table')

  const overview = useQuery({
    queryKey: ['europe', seasonId],
    queryFn: () => europeApi.overview(seasonId),
  })

  if (overview.isPending) {
    return (
      <Shell>
        <Spinner />
      </Shell>
    )
  }

  if (overview.isError) {
    return (
      <Shell>
        <ErrorNote error={overview.error} />
      </Shell>
    )
  }

  // A save from before Europe moved into the season finishes its old cup.
  if (overview.data.length === 0) return <CupPage />

  const competition =
    overview.data.find((c) => c.kind === picked) ?? overview.data[0]

  const hasKnockouts = competition.matches.some(
    (m) => m.round !== null && m.round !== CupRound.LeaguePhase,
  )

  return (
    <Shell>
      <header className="mb-5 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h2 className="page-title">Avropa</h2>
          <p className="mt-0.5 text-sm text-muted">
            Avropa matçları həftə ortası oynanılır: Çempionlar Liqası 2-ci və 3-cü gün, Avropa
            və Konfrans liqaları 4-cü gün.
          </p>
        </div>
        <nav className="flex gap-1 rounded-lg border border-line bg-panel p-1" aria-label="Turnir">
          {overview.data.map((c) => (
            <button
              key={c.competitionId}
              type="button"
              onClick={() => setPicked(c.kind)}
              className={`rounded-md px-3 py-1.5 text-sm transition-colors ${
                c.kind === competition.kind
                  ? 'bg-accent/15 font-semibold text-accent'
                  : 'text-muted hover:text-text'
              }`}
            >
              {COMPETITION_LABELS[c.kind]}
            </button>
          ))}
        </nav>
      </header>

      {competition.winnerName && (
        <div className="mb-5 flex items-center gap-3 rounded-lg border border-draw/40 bg-draw/10 px-4 py-3">
          <Icon name="cup" size={20} className="text-draw" />
          <div>
            <p className="text-[0.65rem] tracking-wide text-muted uppercase">
              {COMPETITION_LABELS[competition.kind]} qalibi
            </p>
            <p className="font-bold text-draw">{competition.winnerName}</p>
          </div>
        </div>
      )}

      {competition.currentRound !== null && !competition.winnerName && (
        <p className="mb-4 text-sm">
          <span className="text-muted">İndiki mərhələ: </span>
          <span className="font-semibold">{CUP_ROUND_LABELS[competition.currentRound]}</span>
        </p>
      )}

      <div className="mb-4 flex gap-4 border-b border-line text-sm">
        <Tab active={view === 'table'} onClick={() => setView('table')}>
          Cədvəl
        </Tab>
        <Tab active={view === 'matchdays'} onClick={() => setView('matchdays')}>
          Turlar
        </Tab>
        <Tab active={view === 'knockout'} onClick={() => setView('knockout')}>
          Pley-off
        </Tab>
      </div>

      {view === 'table' && <PhaseTable competition={competition} />}
      {view === 'matchdays' && <Matchdays matches={competition.matches} />}
      {view === 'knockout' &&
        (hasKnockouts ? (
          <Knockouts matches={competition.matches} />
        ) : (
          <p className="rounded-lg border border-dashed border-line py-10 text-center text-sm text-muted">
            Pley-off mərhələsi liqa mərhələsi bitəndən sonra başlayır.
          </p>
        ))}
    </Shell>
  )
}

function Tab({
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
      className={`-mb-px border-b-2 px-1 pb-2 transition-colors ${
        active ? 'border-accent font-semibold text-text' : 'border-transparent text-muted hover:text-text'
      }`}
    >
      {children}
    </button>
  )
}

function zoneOf(row: EuropeTableRow, competition: EuropeOverview) {
  if (row.rank <= competition.directPlaces) return 'direct'
  if (row.rank <= competition.lastPlayoffPlace) return 'playoff'
  return 'out'
}

const ZONE_BORDER = {
  direct: 'border-l-win',
  playoff: 'border-l-draw',
  out: 'border-l-transparent',
} as const

function PhaseTable({ competition }: { competition: EuropeOverview }) {
  return (
    <section>
      <div className="overflow-x-auto rounded-lg border border-line bg-panel">
        <table className="w-full text-sm">
          <thead className="text-[0.7rem] tracking-wide text-muted uppercase">
            <tr className="border-b border-line">
              <th className="py-2 pr-2 pl-3 text-left">#</th>
              <th className="py-2 pr-2 text-left">Klub</th>
              <th className="py-2 px-1.5 text-right" title="Oyun">O</th>
              <th className="py-2 px-1.5 text-right" title="Qələbə">Q</th>
              <th className="py-2 px-1.5 text-right" title="Heç-heçə">H</th>
              <th className="py-2 px-1.5 text-right" title="Məğlubiyyət">M</th>
              <th className="py-2 px-1.5 text-right" title="Vurulan və buraxılan qollar">Qol</th>
              <th className="py-2 px-1.5 text-right" title="Qol fərqi">F</th>
              <th className="py-2 pr-3 pl-1.5 text-right" title="Xal">X</th>
            </tr>
          </thead>
          <tbody>
            {competition.table.map((row) => (
              <tr
                key={row.teamId}
                className={`border-l-2 border-t border-t-line/40 ${ZONE_BORDER[zoneOf(row, competition)]} ${
                  row.eliminated ? 'text-muted' : ''
                }`}
              >
                <td className="py-1.5 pr-2 pl-3 text-muted tabular-nums">{row.rank}</td>
                <td className="py-1.5 pr-2">
                  <span className="flex items-center gap-2">
                    <TeamCrest name={row.teamName} logoUrl={row.logoUrl} size="xs" />
                    <span className="truncate">{row.teamName}</span>
                    <span className="hidden shrink-0 text-[0.65rem] text-muted sm:inline">
                      {countryName(row.country)}
                    </span>
                  </span>
                </td>
                <td className="py-1.5 px-1.5 text-right tabular-nums">{row.played}</td>
                <td className="py-1.5 px-1.5 text-right tabular-nums">{row.won}</td>
                <td className="py-1.5 px-1.5 text-right tabular-nums">{row.drawn}</td>
                <td className="py-1.5 px-1.5 text-right tabular-nums">{row.lost}</td>
                <td className="py-1.5 px-1.5 text-right tabular-nums text-muted">
                  {row.goalsFor}:{row.goalsAgainst}
                </td>
                <td className="py-1.5 px-1.5 text-right tabular-nums">
                  {row.goalsFor - row.goalsAgainst > 0 ? '+' : ''}
                  {row.goalsFor - row.goalsAgainst}
                </td>
                <td className="py-1.5 pr-3 pl-1.5 text-right font-bold tabular-nums">{row.points}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <ul className="mt-3 flex flex-wrap gap-x-5 gap-y-1 text-xs text-muted">
        <li className="flex items-center gap-1.5">
          <span className="inline-block h-3 w-1 rounded bg-win" /> 1–{competition.directPlaces}:
          birbaşa {competition.directPlaces === 8 ? '1/8 finala' : '1/4 finala'}
        </li>
        <li className="flex items-center gap-1.5">
          <span className="inline-block h-3 w-1 rounded bg-draw" /> {competition.directPlaces + 1}–
          {competition.lastPlayoffPlace}: pley-off
        </li>
        {competition.table.length > competition.lastPlayoffPlace && (
          <li>
            {competition.lastPlayoffPlace + 1}–{competition.table.length}: mübarizədən çıxır
          </li>
        )}
      </ul>
    </section>
  )
}

function Matchdays({ matches }: { matches: Match[] }) {
  const phase = matches.filter((m) => m.round === CupRound.LeaguePhase)
  const weeks = [...new Set(phase.map((m) => m.weekNumber))].sort((a, b) => a - b)

  return (
    <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
      {weeks.map((week, index) => (
        <section key={week} className="rounded-lg border border-line bg-panel p-3">
          <h3 className="mb-2 flex items-baseline justify-between card-title">
            <span>{index + 1}-ci tur</span>
            <span className="text-xs font-normal text-muted">{week}-ci həftə</span>
          </h3>
          <ul className="space-y-1">
            {phase
              .filter((m) => m.weekNumber === week)
              .sort((a, b) => a.day - b.day)
              .map((m) => (
                <MatchLine key={m.id} match={m} />
              ))}
          </ul>
        </section>
      ))}
    </div>
  )
}

function MatchLine({ match }: { match: Match }) {
  const line = (
    <>
      <span className="flex flex-1 items-center justify-end gap-1.5 truncate text-right">
        <span className="truncate">{match.homeTeamName}</span>
        <TeamCrest name={match.homeTeamName} logoUrl={match.homeTeamLogoUrl} size="xs" />
      </span>
      <span className="w-12 shrink-0 text-center font-semibold tabular-nums">
        {match.isPlayed ? `${match.homeGoals}–${match.awayGoals}` : <span className="text-muted">–</span>}
      </span>
      <span className="flex flex-1 items-center gap-1.5 truncate">
        <TeamCrest name={match.awayTeamName} logoUrl={match.awayTeamLogoUrl} size="xs" />
        <span className="truncate">{match.awayTeamName}</span>
      </span>
    </>
  )

  return (
    <li
      className={`flex items-center gap-2 rounded px-1.5 py-1 text-xs ${
        match.isUserMatch ? 'bg-win/10 font-medium' : ''
      }`}
    >
      {match.isUserMatch && !match.isPlayed ? (
        <Link to={`/matches/${match.id}/live`} className="flex flex-1 items-center gap-2 hover:text-win">
          {line}
        </Link>
      ) : (
        line
      )}
    </li>
  )
}

export interface Tie {
  tieId: string
  slot: number
  legs: Match[]
}

export function tiesOf(matches: Match[], round: CupRound): Tie[] {
  const byTie = new Map<string, Match[]>()
  for (const m of matches) {
    if (m.round !== round || !m.tieId) continue
    byTie.set(m.tieId, [...(byTie.get(m.tieId) ?? []), m])
  }

  return [...byTie.entries()]
    .map(([tieId, legs]) => ({
      tieId,
      slot: Number(legs[0].groupName?.slice(1) ?? 0),
      legs: legs.sort((a, b) => (a.leg ?? 1) - (b.leg ?? 1)),
    }))
    .sort((a, b) => a.slot - b.slot)
}

function Knockouts({ matches }: { matches: Match[] }) {
  const rounds = KNOCKOUT_ORDER.map((round) => ({ round, ties: tiesOf(matches, round) }))
  // A round that has not been drawn yet still gets its column, except the
  // last 16 in a bracket that never has one.
  const hasRoundOf16 = matches.length > 0 && matches.some((m) => m.round === CupRound.RoundOf16)
  const playoffTies = rounds[0].ties.length
  const shown = rounds.filter(
    ({ round }) => round !== CupRound.RoundOf16 || hasRoundOf16 || playoffTies === 8,
  )

  return (
    <div className={`grid gap-4 ${shown.length === 5 ? 'lg:grid-cols-5' : 'lg:grid-cols-4'}`}>
      {shown.map(({ round, ties }) => (
        <section key={round}>
          <h3 className="mb-2.5 text-center text-xs font-semibold tracking-wide text-muted uppercase">
            {CUP_ROUND_LABELS[round]}
          </h3>
          {ties.length === 0 ? (
            <div className="rounded-lg border border-dashed border-line py-8 text-center text-xs text-muted">
              Hələ püşk atılmayıb
            </div>
          ) : (
            <div className="flex h-full flex-col justify-around gap-3">
              {ties.map((tie) => (
                <TieCard key={tie.tieId} tie={tie} />
              ))}
            </div>
          )}
        </section>
      ))}
    </div>
  )
}

export function TieCard({ tie }: { tie: Tie }) {
  const first = tie.legs[0]
  const homeId = first.homeTeamId
  const played = tie.legs.filter((l) => l.isPlayed)
  const complete = played.length === tie.legs.length

  let homeAgg = 0
  let awayAgg = 0
  for (const leg of played) {
    const sameWay = leg.homeTeamId === homeId
    homeAgg += sameWay ? leg.homeGoals : leg.awayGoals
    awayAgg += sameWay ? leg.awayGoals : leg.homeGoals
  }

  const decider = tie.legs[tie.legs.length - 1]
  const onPenalties = complete && decider.homePenalties !== null && decider.awayPenalties !== null
  let winnerId: string | null = null
  if (complete) {
    if (homeAgg !== awayAgg) winnerId = homeAgg > awayAgg ? homeId : first.awayTeamId
    else if (onPenalties)
      winnerId =
        decider.homePenalties! > decider.awayPenalties! ? decider.homeTeamId : decider.awayTeamId
  }

  const isUserTie = tie.legs.some((l) => l.isUserMatch)

  return (
    <div
      className={`rounded-lg border bg-panel p-3 ${
        complete ? 'border-line' : isUserTie ? 'border-win/50' : 'border-accent/40'
      }`}
    >
      <TieSide
        name={first.homeTeamName}
        logoUrl={first.homeTeamLogoUrl}
        goals={played.length ? homeAgg : null}
        winner={winnerId === homeId}
        settled={complete}
      />
      <TieSide
        name={first.awayTeamName}
        logoUrl={first.awayTeamLogoUrl}
        goals={played.length ? awayAgg : null}
        winner={winnerId === first.awayTeamId}
        settled={complete}
      />
      <p className="mt-2 flex items-center justify-between border-t border-line/60 pt-2 text-[0.65rem] text-muted">
        <span>
          {played.length
            ? `(${played.map((l) => `${l.homeGoals}–${l.awayGoals}`).join(' / ')})`
            : 'Oynanılmayıb'}
        </span>
        {onPenalties && (
          <span className="text-draw">
            penaltilər {decider.homePenalties}–{decider.awayPenalties}
          </span>
        )}
      </p>
    </div>
  )
}

function TieSide({
  name,
  logoUrl,
  goals,
  winner,
  settled,
}: {
  name: string
  logoUrl: string | null
  goals: number | null
  winner: boolean
  settled: boolean
}) {
  return (
    <div
      className={`flex items-center gap-2 py-0.5 text-sm ${
        settled && !winner ? 'text-muted' : ''
      } ${winner ? 'font-semibold' : ''}`}
    >
      <TeamCrest name={name} logoUrl={logoUrl} size="xs" />
      <span className="flex-1 truncate">{name}</span>
      <span className="tabular-nums">{goals ?? ''}</span>
    </div>
  )
}
