import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'

import { seasonApi } from '@/api/endpoints'
import { EventFeed } from '@/components/EventFeed'
import { MatchStatsPanel } from '@/components/MatchStatsPanel'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { RoleChip } from '@/components/ui/Badge'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { PlayerLink } from '@/components/PlayerLink'
import type { PlayerMatchRow } from '@/types'

type Tab = 'stats' | 'players' | 'events'

const TABS: { id: Tab; label: string }[] = [
  { id: 'stats', label: 'Statistika' },
  { id: 'players', label: 'Oyunçular' },
  { id: 'events', label: 'Hadisələr' },
]

/** A played match in full: the numbers, every player's line, the timeline. */
export function MatchDetailPage() {
  const { seasonId = '', matchId = '' } = useParams()
  const [tab, setTab] = useState<Tab>('stats')

  const detail = useQuery({
    queryKey: ['match-detail', seasonId, matchId],
    queryFn: () => seasonApi.matchDetail(seasonId, matchId),
    enabled: Boolean(seasonId && matchId),
  })

  if (detail.isPending)
    return (
      <Shell>
        <Spinner />
      </Shell>
    )

  if (detail.isError)
    return (
      <Shell>
        <ErrorNote error={detail.error} />
      </Shell>
    )

  const d = detail.data
  const m = d.match
  const hasStats = d.homeStats !== null && d.awayStats !== null
  const best = [...d.homePlayers, ...d.awayPlayers].find((p) => p.playerId === d.playerOfTheMatchId)

  return (
    <Shell>
      <Link to={`/seasons/${seasonId}`} className="text-xs text-muted hover:text-text">
        ← İdarə panelinə qayıt
      </Link>

      <header className="mt-3 mb-5 rounded-lg border border-line bg-panel p-5">
        <p className="mb-3 text-center text-xs text-muted">{m.competitionName}</p>
        <div className="flex items-center justify-center gap-4">
          <TeamSide name={m.homeTeamName} logoUrl={m.homeTeamLogoUrl} />
          <p className="text-4xl font-pitch font-black tabular-nums">
            {m.homeGoals} – {m.awayGoals}
          </p>
          <TeamSide name={m.awayTeamName} logoUrl={m.awayTeamLogoUrl} />
        </div>
        {m.homePenalties !== null && m.awayPenalties !== null && (
          <p className="mt-2 text-center text-xs text-muted">
            Penaltilər: {m.homePenalties} – {m.awayPenalties}
          </p>
        )}
        {hasStats && (
          <p className="mt-2 text-center text-xs text-muted tabular-nums">
            xG {d.homeStats!.xg.toFixed(2)} – {d.awayStats!.xg.toFixed(2)}
          </p>
        )}
        {d.moments && d.moments.taken + d.moments.faced > 0 && (
          <p className="mt-2 text-center text-xs text-muted">
            Həlledici anlar: {d.moments.taken > 0 && `${d.moments.scored}/${d.moments.taken} zərbə qol oldu`}
            {d.moments.taken > 0 && d.moments.faced > 0 && ' · '}
            {d.moments.faced > 0 && `${d.moments.saved}/${d.moments.faced} penalti dayandırıldı`}
          </p>
        )}
        {best && (
          <p className="mt-3 text-center text-sm">
            <span className="text-muted">Matçın oyunçusu: </span>
            <span className="font-semibold text-draw">{best.name}</span>
            <span className="text-muted"> · {best.rating?.toFixed(1)}</span>
          </p>
        )}
      </header>

      {!hasStats ? (
        <>
          <EmptyNote>Bu matç statistika saxlanmağa başlamazdan əvvəl oynanılıb.</EmptyNote>
          <div className="mt-4">
            <EventFeed events={m.events} homeTeamId={m.homeTeamId} emptyLabel="Bu matçda qol olmadı." />
          </div>
        </>
      ) : (
        <>
          <nav className="mb-4 flex gap-1 rounded-lg border border-line bg-panel p-1" aria-label="Bölmə">
            {TABS.map((t) => (
              <button
                key={t.id}
                type="button"
                onClick={() => setTab(t.id)}
                className={`flex-1 rounded-md px-3 py-1.5 text-sm transition-colors ${
                  tab === t.id ? 'bg-accent/15 font-semibold text-accent' : 'text-muted hover:text-text'
                }`}
              >
                {t.label}
              </button>
            ))}
          </nav>

          {tab === 'stats' && (
            <MatchStatsPanel
              home={d.homeStats!}
              away={d.awayStats!}
              homeName={m.homeTeamName}
              awayName={m.awayTeamName}
            />
          )}

          {tab === 'players' && (
            <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
              <PlayerTable title={m.homeTeamName} rows={d.homePlayers} best={d.playerOfTheMatchId} />
              <PlayerTable title={m.awayTeamName} rows={d.awayPlayers} best={d.playerOfTheMatchId} />
            </div>
          )}

          {tab === 'events' && (
            <EventFeed events={m.events} homeTeamId={m.homeTeamId} emptyLabel="Bu matçda qol olmadı." />
          )}
        </>
      )}
    </Shell>
  )
}

function TeamSide({ name, logoUrl }: { name: string; logoUrl: string | null }) {
  return (
    <div className="flex w-40 flex-col items-center gap-2 text-center">
      <TeamCrest name={name} logoUrl={logoUrl} size="lg" />
      <span className="text-sm font-semibold">{name}</span>
    </div>
  )
}

function ratingClass(rating: number | null) {
  if (rating === null) return 'text-muted'
  if (rating >= 8) return 'bg-win/20 text-win'
  if (rating >= 7) return 'bg-accent/15 text-accent'
  if (rating >= 6) return 'bg-white/5 text-text'
  return 'bg-loss/15 text-loss'
}

function PlayerTable({ title, rows, best }: { title: string; rows: PlayerMatchRow[]; best: string | null }) {
  return (
    <div className="overflow-x-auto rounded-lg border border-line bg-panel">
      <p className="border-b border-line px-3 py-2 text-sm font-semibold">{title}</p>
      <table className="w-full text-xs">
        <thead className="text-muted">
          <tr className="text-left">
            <th className="px-3 py-1.5 font-normal">Oyunçu</th>
            <th className="px-1 py-1.5 font-normal" title="Dəqiqə">Dəq</th>
            <th className="px-1 py-1.5 font-normal" title="Qol">Q</th>
            <th className="px-1 py-1.5 font-normal" title="Məhsuldar ötürmə">Ö</th>
            <th className="px-1 py-1.5 font-normal" title="Zərbə / qapıya">Zərbə</th>
            <th className="px-1 py-1.5 font-normal" title="Gözlənilən qollar">xG</th>
            <th className="px-1 py-1.5 font-normal" title="Zərbəyə gətirən ötürmə">Açar</th>
            <th className="px-1 py-1.5 font-normal" title="Top almalar və kəsmələr">Top al.</th>
            <th className="px-1 py-1.5 font-normal" title="Xilasetmələr">Xil.</th>
            <th className="px-3 py-1.5 text-right font-normal">Reytinq</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((r) => (
            <tr key={r.playerId} className={`border-t border-line/60 ${r.started ? '' : 'text-muted'}`}>
              <td className="px-3 py-1.5">
                <div className="flex items-center gap-1.5">
                  <RoleChip role={r.role} />
                  <PlayerLink playerId={r.playerId} name={r.name} className="truncate" />
                  {r.playerId === best && <span title="Matçın oyunçusu">★</span>}
                  {r.yellowCards > 0 && r.redCards === 0 && <span className="text-draw">▮</span>}
                  {r.redCards > 0 && <span className="text-loss">▮</span>}
                  {!r.started && <span className="text-[0.6rem]">(əvəz)</span>}
                </div>
              </td>
              <td className="px-1 py-1.5 tabular-nums">{r.minutes}</td>
              <td className="px-1 py-1.5 tabular-nums">{r.goals || ''}</td>
              <td className="px-1 py-1.5 tabular-nums">{r.assists || ''}</td>
              <td className="px-1 py-1.5 tabular-nums">
                {r.shots ? `${r.shots}/${r.shotsOnTarget}` : ''}
              </td>
              <td className="px-1 py-1.5 tabular-nums">{r.xg ? r.xg.toFixed(2) : ''}</td>
              <td className="px-1 py-1.5 tabular-nums">{r.keyPasses || ''}</td>
              <td className="px-1 py-1.5 tabular-nums">{r.tackles || ''}</td>
              <td className="px-1 py-1.5 tabular-nums">{r.saves || ''}</td>
              <td className="px-3 py-1.5 text-right">
                <span className={`rounded px-1.5 py-0.5 font-semibold tabular-nums ${ratingClass(r.rating)}`}>
                  {r.rating?.toFixed(1) ?? '–'}
                </span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

