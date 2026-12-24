import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'

import { seasonApi } from '@/api/endpoints'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { PositionBadge } from '@/components/ui/Badge'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { Position, type PlayerPastSeason, type PlayerSeasonMatch, type PlayerSeasonTotals } from '@/types'
import { PlayerAvatar } from '@/components/ui/PlayerAvatar'

/** A player's season: who he is, the totals, and every match he played. */
export function PlayerSeasonPage() {
  const { seasonId = '', playerId = '' } = useParams()

  const page = useQuery({
    queryKey: ['player-season', seasonId, playerId],
    queryFn: () => seasonApi.playerSeason(seasonId, playerId),
    enabled: Boolean(seasonId && playerId),
  })

  if (page.isPending)
    return (
      <Shell>
        <Spinner />
      </Shell>
    )

  if (page.isError)
    return (
      <Shell>
        <ErrorNote error={page.error} />
      </Shell>
    )

  const p = page.data
  const keepsSheets = p.position === Position.GK || p.position === Position.DEF

  return (
    <Shell>
      <Link to={`/seasons/${seasonId}/teams/${p.teamId}`} className="text-xs text-muted hover:text-ink">
        ← {p.teamName}
      </Link>

      <header className="card mt-3 mb-5 flex items-center gap-5">
        <span className="relative">
          <PlayerAvatar name={p.name} position={p.position} size="lg" className="size-16 text-lg" />
          <span className="absolute -right-1.5 -bottom-1.5">
            <TeamCrest name={p.teamName} logoUrl={p.teamLogoUrl} size="sm" />
          </span>
        </span>
        <div className="min-w-0">
          <h2 className="page-title truncate">{p.name}</h2>
          <div className="mt-1 flex flex-wrap items-center gap-2 text-sm text-muted">
            <PositionBadge position={p.position} />
            <span>#{p.shirtNumber}</span>
            <span>·</span>
            <span>{p.age} yaş</span>
            <span>·</span>
            <span>{p.nationality}</span>
            <span>·</span>
            <span>{p.teamName}</span>
          </div>
        </div>
      </header>

      <Totals totals={p.totals} keepsSheets={keepsSheets} />

      <section className="glass-card mt-4">
        <h3 className="mb-2 card-title">Bu mövsümün matçları</h3>
        {p.matches.length === 0 ? (
          <EmptyNote>Bu mövsüm hələ meydana çıxmayıb.</EmptyNote>
        ) : (
          <MatchTable seasonId={seasonId} matches={p.matches} />
        )}
      </section>

      {p.history.length > 0 && (
        <section className="glass-card mt-4">
          <h3 className="mb-2 card-title">Keçmiş mövsümlər</h3>
          <HistoryTable history={p.history} keepsSheets={keepsSheets} />
        </section>
      )}
    </Shell>
  )
}

function Totals({ totals: t, keepsSheets }: { totals: PlayerSeasonTotals; keepsSheets: boolean }) {
  const items: { label: string; value: string | number; hint?: string }[] = [
    { label: 'Oyun', value: t.appearances, hint: `${t.starts} dəfə əsas heyətdə` },
    { label: 'Dəqiqə', value: t.minutes },
    { label: 'Qol', value: t.goals, hint: `xG ${t.xg.toFixed(2)} · ${t.shots} zərbə` },
    { label: 'Assist', value: t.assists },
    { label: 'Orta reytinq', value: t.averageRating?.toFixed(2) ?? '–' },
    { label: 'Matçın oyunçusu', value: t.playerOfTheMatch },
    { label: 'Vərəqələr', value: `${t.yellowCards} / ${t.redCards}`, hint: 'sarı / qırmızı' },
  ]
  if (keepsSheets) items.push({ label: 'Quru oyun', value: t.cleanSheets, hint: 'ən azı 60 dəqiqə' })

  return (
    <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
      {items.map((item) => (
        <div key={item.label} className="glass-card">
          <p className="text-[0.7rem] tracking-wide text-muted uppercase">{item.label}</p>
          <p className="mt-1 text-2xl font-pitch font-black tabular-nums">{item.value}</p>
          {item.hint && <p className="text-[0.7rem] text-muted">{item.hint}</p>}
        </div>
      ))}
    </div>
  )
}

function HistoryTable({ history, keepsSheets }: { history: PlayerPastSeason[]; keepsSheets: boolean }) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-sm">
        <thead className="text-xs text-muted uppercase">
          <tr>
            <th className="px-2 py-1.5 text-left font-medium">Mövsüm</th>
            <th className="px-2 py-1.5 text-left font-medium">Klub</th>
            <th className="px-2 py-1.5 text-right font-medium" title="Oyun (əsas heyətdə)">Oyun</th>
            <th className="px-2 py-1.5 text-right font-medium">Dəq</th>
            <th className="px-2 py-1.5 text-right font-medium">Qol</th>
            <th className="px-2 py-1.5 text-right font-medium">Ast</th>
            {keepsSheets && <th className="px-2 py-1.5 text-right font-medium">Quru</th>}
            <th className="px-2 py-1.5 text-right font-medium" title="Sarı / qırmızı">Kart</th>
            <th className="px-2 py-1.5 text-right font-medium" title="Matçın oyunçusu">★</th>
            <th className="px-2 py-1.5 text-right font-medium">Reytinq</th>
          </tr>
        </thead>
        <tbody>
          {history.map((h) => (
            <tr key={`${h.year}-${h.teamName}`} className="border-t border-line/60">
              <td className="px-2 py-1.5 text-muted tabular-nums">{h.year}.</td>
              <td className="px-2 py-1.5">{h.teamName}</td>
              <td className="px-2 py-1.5 text-right tabular-nums">
                {h.appearances} <span className="text-[0.7rem] text-muted">({h.starts})</span>
              </td>
              <td className="px-2 py-1.5 text-right tabular-nums">{h.minutes}</td>
              <td className="px-2 py-1.5 text-right font-semibold tabular-nums">{h.goals}</td>
              <td className="px-2 py-1.5 text-right tabular-nums">{h.assists}</td>
              {keepsSheets && <td className="px-2 py-1.5 text-right tabular-nums">{h.cleanSheets}</td>}
              <td className="px-2 py-1.5 text-right tabular-nums text-muted">
                {h.yellowCards}/{h.redCards}
              </td>
              <td className="px-2 py-1.5 text-right tabular-nums">{h.playerOfTheMatch || ''}</td>
              <td className={`px-2 py-1.5 text-right font-bold tabular-nums ${ratingTone(h.averageRating)}`}>
                {h.averageRating?.toFixed(2) ?? '–'}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function ratingTone(rating: number | null) {
  if (rating === null) return 'text-muted'
  if (rating >= 7.5) return 'text-win'
  if (rating >= 6.5) return 'text-ink'
  return 'text-loss'
}

function MatchTable({ seasonId, matches }: { seasonId: string; matches: PlayerSeasonMatch[] }) {
  const clubs = new Set(matches.map((m) => m.teamId)).size

  return (
    <div className="overflow-x-auto">
      <table className="w-full text-sm">
        <thead className="text-xs text-muted uppercase">
          <tr>
            <th className="px-2 py-1.5 text-left font-medium">Həftə</th>
            <th className="px-2 py-1.5 text-left font-medium">Turnir</th>
            {clubs > 1 && <th className="px-2 py-1.5 text-left font-medium">Klub</th>}
            <th className="px-2 py-1.5 text-left font-medium">Rəqib</th>
            <th className="px-2 py-1.5 text-center font-medium">Hesab</th>
            <th className="px-2 py-1.5 text-right font-medium">Dəq</th>
            <th className="px-2 py-1.5 text-right font-medium">Qol</th>
            <th className="px-2 py-1.5 text-right font-medium">Ast</th>
            <th className="px-2 py-1.5 text-right font-medium">Kart</th>
            <th className="px-2 py-1.5 text-right font-medium">Reytinq</th>
          </tr>
        </thead>
        <tbody>
          {matches.map((m) => {
            const tone =
              m.goalsFor > m.goalsAgainst ? 'text-win' : m.goalsFor === m.goalsAgainst ? 'text-draw' : 'text-loss'
            return (
              <tr key={m.matchId} className="border-t border-line/60 hover:bg-white/5">
                <td className="px-2 py-1.5 text-muted tabular-nums">{m.week}</td>
                <td className="max-w-40 truncate px-2 py-1.5 text-muted">{m.competition}</td>
                {clubs > 1 && <td className="px-2 py-1.5 text-muted">{m.teamName}</td>}
                <td className="px-2 py-1.5">
                  <span className="text-muted">{m.atHome ? 'ev · ' : 'səfər · '}</span>
                  {m.opponent}
                </td>
                <td className="px-2 py-1.5 text-center">
                  <Link
                    to={`/seasons/${seasonId}/matches/${m.matchId}`}
                    className={`font-bold tabular-nums hover:underline ${tone}`}
                  >
                    {m.goalsFor}–{m.goalsAgainst}
                  </Link>
                </td>
                <td className="px-2 py-1.5 text-right tabular-nums">
                  {m.minutes}
                  {!m.started && <span className="text-[0.6rem] text-muted"> (əvəz)</span>}
                </td>
                <td className="px-2 py-1.5 text-right tabular-nums">{m.goals || ''}</td>
                <td className="px-2 py-1.5 text-right tabular-nums">{m.assists || ''}</td>
                <td className="px-2 py-1.5 text-right">
                  {m.yellowCards > 0 && m.redCards === 0 && <span className="text-draw">▮</span>}
                  {m.redCards > 0 && <span className="text-loss">▮</span>}
                </td>
                <td className={`px-2 py-1.5 text-right font-bold tabular-nums ${ratingTone(m.rating)}`}>
                  {m.rating?.toFixed(1) ?? '–'}
                  {m.playerOfTheMatch && <span title="Matçın oyunçusu"> ★</span>}
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
