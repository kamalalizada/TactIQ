import type { UseQueryResult } from '@tanstack/react-query'
import { Link } from 'react-router-dom'

import { ErrorNote, Spinner } from '@/components/States'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { zoneFor, zonesShown } from '@/lib/leagues'
import type { LeagueZones, StandingsRow } from '@/types'

/**
 * The league table down the right of the portal: every club in one column,
 * the places that lead somewhere marked by a bar at the edge, the manager's
 * club lit. The full table, with every column, is a click away.
 */
export function StandingsPanel({
  name,
  standings,
  userTeamId,
  zones,
  seasonId,
}: {
  name: string | undefined
  standings: UseQueryResult<StandingsRow[]>
  userTeamId?: string | null
  zones?: LeagueZones | null
  seasonId: string
}) {
  const rows = standings.data ?? []

  return (
    <section className="portal-tile flex min-h-0 flex-col p-0 xl:max-h-[calc(100vh-7.5rem)]">
      <header className="border-b border-line/80 px-4 pt-4 pb-3">
        <Link
          to={`/seasons/${seasonId}/table`}
          className="font-pitch text-[1.05rem] leading-none font-bold tracking-[0.04em] text-title uppercase transition-colors [font-stretch:70%] hover:text-accent"
        >
          Cədvəl
        </Link>
        {name && <p className="mt-1.5 truncate font-mono text-[0.62rem] tracking-[0.12em] text-muted uppercase">{name}</p>}
      </header>

      {standings.isPending && <Spinner />}
      {standings.isError && (
        <div className="px-4">
          <ErrorNote error={standings.error} />
        </div>
      )}

      {rows.length > 0 && (
        <>
          <div className="grid grid-cols-[1.6rem_1fr_1.8rem_2.2rem_2.2rem] gap-1 px-4 pt-2.5 pb-1.5 font-mono text-[0.58rem] tracking-[0.12em] text-muted uppercase">
            <span>#</span>
            <span>Klub</span>
            <span className="text-right" title="Oyun">O</span>
            <span className="text-right" title="Qol fərqi">F</span>
            <span className="text-right" title="Xal">Xal</span>
          </div>

          <ol className="scroll-list min-h-0 flex-1 px-2">
            {rows.map((row) => {
              const zone = zoneFor(row.rank, rows.length, zones)
              const mine = row.teamId === userTeamId
              return (
                <li key={row.teamId}>
                  <Link
                    to={`/seasons/${seasonId}/teams/${row.teamId}`}
                    className={`relative grid grid-cols-[1.6rem_1fr_1.8rem_2.2rem_2.2rem] items-center gap-1 rounded-[3px] py-[0.42rem] pr-2 pl-3 text-[0.8rem] transition-colors ${
                      mine ? 'user-row font-semibold' : 'hover:bg-white/[0.035]'
                    }`}
                  >
                    <span
                      aria-hidden
                      className={`absolute top-1 bottom-1 left-0.5 w-[2px] ${zone?.bar ?? 'bg-transparent'}`}
                    />
                    <span className="text-muted tabular-nums">{row.rank}</span>
                    <span className="flex min-w-0 items-center gap-2">
                      <TeamCrest name={row.teamName} logoUrl={row.logoUrl} size="xs" />
                      <span className={`truncate ${mine ? 'text-ink' : 'text-ink/85'}`}>{row.teamName}</span>
                    </span>
                    <span className="text-right text-muted tabular-nums">{row.played}</span>
                    <span className="text-right text-muted tabular-nums">
                      {row.goalDifference > 0 ? `+${row.goalDifference}` : row.goalDifference}
                    </span>
                    <span className="text-right font-bold tabular-nums">{row.points}</span>
                  </Link>
                </li>
              )
            })}
          </ol>

          <ul className="flex flex-wrap gap-x-3 gap-y-1 border-t border-line/80 px-4 py-2.5 text-[0.65rem] text-muted">
            {zonesShown(rows.length, zones).map((zone) => (
              <li key={zone.label} className="flex items-center gap-1.5">
                <span className={`h-2.5 w-[2px] ${zone.bar}`} />
                {zone.label}
              </li>
            ))}
          </ul>
        </>
      )}
    </section>
  )
}
