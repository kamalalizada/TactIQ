import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router-dom'

import { seasonApi } from '@/api/endpoints'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { PlayerLink } from '@/components/PlayerLink'
import { Shell } from '@/components/Shell'
import { MomentStatsPanel } from '@/components/moments/MomentStatsPanel'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { PositionBadge } from '@/components/ui/Badge'
import { isClubLeague } from '@/lib/leagues'
import {
  CompetitionKind,
  type CompetitionSummary,
  type PlayerStatRow,
  type TeamFormRow,
  type TeamXgRow,
} from '@/types'
import { PlayerAvatar } from '@/components/ui/PlayerAvatar'
import { countryName } from '@/lib/countries'

/**
 * The competitions the picker offers, in groups. A promotion play-off is a
 * handful of matches and has no charts worth reading, so it is left out.
 */
const GROUPS: { label: string; kinds: CompetitionKind[] }[] = [
  { label: 'Liqalar', kinds: [CompetitionKind.League] },
  { label: 'Ölkə kubokları', kinds: [CompetitionKind.DomesticCup] },
  {
    label: 'Avropa',
    kinds: [CompetitionKind.ChampionsLeague, CompetitionKind.EuropaLeague, CompetitionKind.ConferenceLeague],
  },
]

/** The line under the heading: a league or cup by its country, a European one as Europe's. */
function describe(competition: CompetitionSummary) {
  return `${competition.name} · ${competition.country ? countryName(competition.country) : 'Avropa'}`
}

type Tab = 'scorers' | 'assists' | 'rating' | 'xg' | 'cards' | 'form'

const TABS: { id: Tab; label: string }[] = [
  { id: 'scorers', label: 'Bombardirlər' },
  { id: 'assists', label: 'Assistlər' },
  { id: 'rating', label: 'Reytinq' },
  { id: 'xg', label: 'xG' },
  { id: 'cards', label: 'Kartlar' },
  { id: 'form', label: 'Komanda Formu' },
]

export function StatisticsPage() {
  const { seasonId = '' } = useParams()
  const [tab, setTab] = useState<Tab>('scorers')
  const [pickedId, setPickedId] = useState<string | null>(null)
  const [showMoments, setShowMoments] = useState(false)

  const season = useQuery({
    queryKey: ['season', seasonId],
    queryFn: () => seasonApi.get(seasonId),
  })

  // Stat rows name a team but carry no crest, so it is resolved from the squads.
  const teams = useQuery({
    queryKey: ['teams', seasonId],
    queryFn: () => seasonApi.teams(seasonId),
  })

  const competitions = season.data?.competitions ?? []
  const groups = GROUPS.map((group) => ({
    label: group.label,
    items: group.kinds.flatMap((kind) => competitions.filter((competition) => competition.kind === kind)),
  })).filter((group) => group.items.length > 0)
  const offered = groups.flatMap((group) => group.items)
  const leagues = offered.filter((competition) => competition.kind === CompetitionKind.League)

  // Default to the league the managed club plays in, so the lists are not a
  // mix of every division in the save.
  const userTeam = teams.data?.find((team) => team.id === season.data?.userTeamId)
  const ownLeague =
    leagues.find((competition) => isClubLeague(competition, userTeam)) ?? leagues[0]
  const selected = offered.find((competition) => competition.id === pickedId) ?? ownLeague

  const stats = useQuery({
    queryKey: ['statistics', seasonId, selected?.id],
    queryFn: () => seasonApi.statistics(seasonId, selected?.id),
    enabled: Boolean(selected?.id),
  })

  const crestFor = (teamId: string) =>
    teams.data?.find((team) => team.id === teamId)?.logoUrl ?? null

  if (season.isPending || stats.isPending) {
    return (
      <Shell>
        <Spinner />
      </Shell>
    )
  }

  if (stats.isError) {
    return (
      <Shell>
        <ErrorNote error={stats.error} />
      </Shell>
    )
  }

  const data = stats.data!

  return (
    <Shell>
      <header className="mb-5 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h2 className="page-title">Statistika</h2>
          {selected && (
            <p className="mt-0.5 text-sm text-muted">
              {describe(selected)}
            </p>
          )}
        </div>

        <div className="flex flex-wrap items-center gap-3">
        {season.data?.userTeamId && (
          <button
            type="button"
            aria-pressed={showMoments}
            onClick={() => setShowMoments((v) => !v)}
            className={`rounded-md border px-3 py-2 text-sm font-semibold transition-colors ${
              showMoments ? 'border-accent bg-accent/10 text-ink' : 'border-line text-muted hover:text-ink'
            }`}
          >
            Əlavə statistika
          </button>
        )}

        {offered.length > 1 && selected && (
          <select
            aria-label="Turnir seç"
            value={selected.id}
            onChange={(event) => setPickedId(event.target.value)}
            className="rounded-md border border-line bg-panel px-3 py-2 text-sm text-ink outline-none focus:border-violet"
          >
            {groups.map((group) => (
              <optgroup key={group.label} label={group.label}>
                {group.items.map((competition) => (
                  <option key={competition.id} value={competition.id}>
                    {competition.name}
                  </option>
                ))}
              </optgroup>
            ))}
          </select>
        )}
        </div>
      </header>

      {showMoments && <MomentStatsPanel seasonId={seasonId} />}

      <div className="mb-6 grid grid-cols-2 gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <StatTile label="Oynanılan matç" value={data.matchesPlayed} />
        <StatTile label="Ümumi qol" value={data.totalGoals} />
        <StatTile label="Matç başına qol" value={data.goalsPerMatch.toFixed(2)} />
        <StatTile label="Ən böyük qələbə" value={data.biggestWin ?? '—'} small />
      </div>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-[1fr_20rem]">
        <section className="rounded-lg border border-line bg-panel">
          <div className="flex overflow-x-auto border-b border-line">
            {TABS.map((item) => (
              <button
                key={item.id}
                type="button"
                onClick={() => setTab(item.id)}
                aria-pressed={tab === item.id}
                className={`shrink-0 border-b-2 px-4 py-2.5 text-sm font-medium transition-colors ${
                  tab === item.id
                    ? 'border-accent text-accent'
                    : 'border-transparent text-muted hover:text-ink'
                }`}
              >
                {item.label}
              </button>
            ))}
          </div>

          <div className="scroll-list max-h-[28rem] p-1">
            {tab === 'scorers' && (
              <PlayerTable rows={data.topScorers} metric="goals" crestFor={crestFor} />
            )}
            {tab === 'assists' && (
              <PlayerTable rows={data.topAssists} metric="assists" crestFor={crestFor} />
            )}
            {tab === 'rating' && (
              <PlayerTable rows={data.topRated ?? []} metric="averageRating" crestFor={crestFor} />
            )}
            {tab === 'xg' && <XgTable rows={data.teamXg ?? []} crestFor={crestFor} />}
            {tab === 'cards' && <CardsTable rows={data.mostBooked} crestFor={crestFor} />}
            {tab === 'form' && <FormTable rows={data.form} crestFor={crestFor} />}
          </div>
        </section>

        <aside>
          <h3 className="mb-2.5 card-title">Komanda Formu</h3>
          <div className="scroll-list max-h-[28rem] rounded-lg border border-line bg-panel p-1">
            <FormTable rows={data.form} compact crestFor={crestFor} />
          </div>
          <p className="mt-2 text-[0.7rem] text-muted">Son beş nəticə, yenidən köhnəyə.</p>
        </aside>
      </div>
    </Shell>
  )
}

function StatTile({
  label,
  value,
  small,
}: {
  label: string
  value: string | number
  small?: boolean
}) {
  return (
    <div className="rounded-[6px] border border-line/80 bg-panel p-4">
      <p className="kicker">{label}</p>
      <p className={`mt-2 font-pitch leading-[0.95] font-black ${small ? 'text-xl uppercase' : 'text-[2.4rem]'}`}>{value}</p>
    </div>
  )
}

function PlayerTable({
  rows,
  metric,
  crestFor,
}: {
  rows: PlayerStatRow[]
  metric: 'goals' | 'assists' | 'averageRating'
  crestFor: (teamId: string) => string | null
}) {
  if (rows.length === 0) return <EmptyNote>Hələ məlumat yoxdur — matç oynayın.</EmptyNote>

  return (
    <table className="w-full text-sm">
      <thead className="text-xs text-muted uppercase">
        <tr>
          <th className="px-3 py-2 text-left font-medium">#</th>
          <th className="px-3 py-2 text-left font-medium">Oyunçu</th>
          <th className="px-3 py-2 text-left font-medium">Komanda</th>
          <th className="px-2 py-2 text-left font-medium">Mövqe</th>
          <th className="px-3 py-2 text-right font-medium text-ink">
            {metric === 'goals' ? 'Qol' : metric === 'assists' ? 'Assist' : 'Orta reytinq'}
          </th>
        </tr>
      </thead>
      <tbody>
        {rows.map((row) => (
          <tr key={row.playerId} className="border-t border-line/60 hover:bg-white/5">
            <td className="px-3 py-2 text-muted">{row.rank}</td>
            <td className="px-3 py-2 font-medium">
              <span className="flex items-center gap-2.5">
                <PlayerAvatar name={row.playerName} position={'position' in row ? row.position : null} size="xs" />
                <PlayerLink playerId={row.playerId} name={row.playerName} />
              </span>
            </td>
            <td className="px-3 py-2 text-muted">
              <span className="flex items-center gap-1.5">
                <TeamCrest name={row.teamName} logoUrl={crestFor(row.teamId)} size="xs" />
                <span className="truncate">{row.teamName}</span>
              </span>
            </td>
            <td className="px-2 py-2">
              <PositionBadge position={row.position} />
            </td>
            <td className="px-3 py-2 text-right font-bold tabular-nums">
              {metric === 'averageRating' ? (row.averageRating?.toFixed(2) ?? '–') : row[metric]}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function CardsTable({
  rows,
  crestFor,
}: {
  rows: PlayerStatRow[]
  crestFor: (teamId: string) => string | null
}) {
  if (rows.length === 0) return <EmptyNote>Hələ vərəqə yoxdur.</EmptyNote>

  return (
    <table className="w-full text-sm">
      <thead className="text-xs text-muted uppercase">
        <tr>
          <th className="px-3 py-2 text-left font-medium">#</th>
          <th className="px-3 py-2 text-left font-medium">Oyunçu</th>
          <th className="px-3 py-2 text-left font-medium">Komanda</th>
          <th className="px-3 py-2 text-right font-medium text-draw">Sarı</th>
          <th className="px-3 py-2 text-right font-medium text-loss">Qırmızı</th>
        </tr>
      </thead>
      <tbody>
        {rows.map((row) => (
          <tr key={row.playerId} className="border-t border-line/60 hover:bg-white/5">
            <td className="px-3 py-2 text-muted">{row.rank}</td>
            <td className="px-3 py-2 font-medium">
              <span className="flex items-center gap-2.5">
                <PlayerAvatar name={row.playerName} position={'position' in row ? row.position : null} size="xs" />
                <PlayerLink playerId={row.playerId} name={row.playerName} />
              </span>
            </td>
            <td className="px-3 py-2 text-muted">
              <span className="flex items-center gap-1.5">
                <TeamCrest name={row.teamName} logoUrl={crestFor(row.teamId)} size="xs" />
                <span className="truncate">{row.teamName}</span>
              </span>
            </td>
            <td className="px-3 py-2 text-right font-bold text-draw">{row.yellowCards}</td>
            <td className="px-3 py-2 text-right font-bold text-loss">{row.redCards}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function FormTable({
  rows,
  compact,
  crestFor,
}: {
  rows: TeamFormRow[]
  compact?: boolean
  crestFor: (teamId: string) => string | null
}) {
  if (rows.length === 0) return <EmptyNote>Hələ matç oynanmayıb.</EmptyNote>

  return (
    <table className="w-full text-sm">
      {!compact && (
        <thead className="text-xs text-muted uppercase">
          <tr>
            <th className="px-3 py-2 text-left font-medium">Komanda</th>
            <th className="px-3 py-2 text-left font-medium">Forma</th>
            <th title="Vurulan qol" className="px-2 py-2 text-right font-medium">VQ</th>
            <th title="Buraxılan qol" className="px-2 py-2 text-right font-medium">BQ</th>
            <th className="px-3 py-2 text-right font-medium text-ink">Xal</th>
          </tr>
        </thead>
      )}
      <tbody>
        {rows.map((row) => (
          <tr key={row.teamId} className="border-t border-line/60 first:border-0 hover:bg-white/5">
            <td className={`px-3 py-2 font-medium ${compact ? 'text-xs' : ''}`}>
              <span className="flex items-center gap-1.5">
                <TeamCrest name={row.teamName} logoUrl={crestFor(row.teamId)} size="xs" />
                <span className="truncate">{row.teamName}</span>
              </span>
            </td>
            <td className="px-3 py-2">
              <div className="flex gap-1">
                {row.form.map((result, index) => (
                  <FormPip key={index} result={result} />
                ))}
              </div>
            </td>
            {!compact && (
              <>
                <td className="px-2 py-2 text-right text-muted">{row.goalsFor}</td>
                <td className="px-2 py-2 text-right text-muted">{row.goalsAgainst}</td>
              </>
            )}
            <td className="px-3 py-2 text-right text-xs font-bold">
              {row.pointsFromForm}
              {compact && <span className="ml-0.5 font-normal text-muted">xal</span>}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function FormPip({ result }: { result: string }) {
  const pips: Record<string, { letter: string; tone: string; word: string }> = {
    W: { letter: 'Q', tone: 'bg-win text-bg', word: 'Qələbə' },
    D: { letter: 'H', tone: 'bg-draw text-bg', word: 'Heç-heçə' },
    L: { letter: 'M', tone: 'bg-loss text-white', word: 'Məğlubiyyət' },
  }
  const pip = pips[result]

  return (
    <span
      title={pip?.word ?? result}
      className={`flex size-5 items-center justify-center rounded-full text-[0.6rem] font-bold ${
        pip?.tone ?? 'bg-white/10 text-muted'
      }`}
    >
      {pip?.letter ?? result}
    </span>
  )
}

/**
 * Expected goals for and against each club beside the real ones. A side
 * scoring well above its xG is finishing hot, or lucky; one far below it is
 * wasting chances.
 */
function XgTable({
  rows,
  crestFor,
}: {
  rows: TeamXgRow[]
  crestFor: (teamId: string) => string | null
}) {
  if (rows.length === 0) return <EmptyNote>Hələ məlumat yoxdur — matç oynayın.</EmptyNote>

  return (
    <table className="w-full text-sm">
      <thead className="text-xs text-muted uppercase">
        <tr>
          <th className="px-3 py-2 text-left font-medium">Komanda</th>
          <th className="px-2 py-2 text-right font-medium" title="Oyun">O</th>
          <th className="px-2 py-2 text-right font-medium" title="Gözlənilən qollar">xG</th>
          <th className="px-2 py-2 text-right font-medium" title="Vurulan qollar">Q</th>
          <th className="px-2 py-2 text-right font-medium" title="Buraxılan gözlənilən qollar">xGA</th>
          <th className="px-2 py-2 text-right font-medium" title="Buraxılan qollar">BQ</th>
          <th className="px-3 py-2 text-right font-medium text-ink" title="xG fərqi">xGF</th>
        </tr>
      </thead>
      <tbody>
        {rows.map((row) => {
          const diff = row.xg - row.xgAgainst
          return (
            <tr key={row.teamId} className="border-t border-line/60 hover:bg-white/5">
              <td className="px-3 py-2">
                <span className="flex items-center gap-1.5">
                  <TeamCrest name={row.teamName} logoUrl={crestFor(row.teamId)} size="xs" />
                  <span className="truncate font-medium">{row.teamName}</span>
                </span>
              </td>
              <td className="px-2 py-2 text-right tabular-nums text-muted">{row.matches}</td>
              <td className="px-2 py-2 text-right tabular-nums">{row.xg.toFixed(1)}</td>
              <td className={`px-2 py-2 text-right tabular-nums ${row.goals > row.xg ? 'text-win' : 'text-loss'}`}>
                {row.goals}
              </td>
              <td className="px-2 py-2 text-right tabular-nums">{row.xgAgainst.toFixed(1)}</td>
              <td className={`px-2 py-2 text-right tabular-nums ${row.goalsAgainst < row.xgAgainst ? 'text-win' : 'text-loss'}`}>
                {row.goalsAgainst}
              </td>
              <td className={`px-3 py-2 text-right font-bold tabular-nums ${diff >= 0 ? 'text-win' : 'text-loss'}`}>
                {diff >= 0 ? '+' : ''}
                {diff.toFixed(1)}
              </td>
            </tr>
          )
        })}
      </tbody>
    </table>
  )
}
