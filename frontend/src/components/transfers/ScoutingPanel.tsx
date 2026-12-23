import { useQuery } from '@tanstack/react-query'

import { scoutingApi } from '@/api/endpoints'
import { money } from '@/lib/money'

/**
 * The manager's scouts: how many are out, and what the latest reports found.
 * Players outside his own league are shown by estimate until a scout reports.
 */
export function ScoutingPanel({ seasonId }: { seasonId: string }) {
  const scouting = useQuery({
    queryKey: ['scouting', seasonId],
    queryFn: () => scoutingApi.get(seasonId),
  })

  if (!scouting.data) return null

  const { reports, pending, maxPending, cost } = scouting.data
  const recent = reports.slice(0, 6)

  return (
    <section className="mb-4 rounded-lg border border-line bg-panel px-4 py-3 text-sm">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span className="font-semibold">Skautlar</span>
        <span className="text-xs text-muted">
          Yolda: {pending}/{maxPending} · hesabat {money(cost)}
        </span>
      </div>
      <p className="mt-1 text-[0.7rem] text-muted">
        Öz liqanızdan kənarda oyunçuların reytinqi təxminidir (≈) və bir neçə xal yanlış ola bilər.
        Skaut növbəti həftədən sonra dəqiq reytinqi gətirir.
      </p>
      {recent.length > 0 && (
        <ul className="mt-2 flex flex-wrap gap-1.5">
          {recent.map((report) => (
            <li
              key={report.playerId}
              className={`rounded-md border px-2 py-1 text-xs ${
                report.isReady ? 'border-win/30 text-ink' : 'border-line text-muted'
              }`}
            >
              {report.playerName}
              {report.isReady ? (
                <span className="ml-1.5 font-bold text-win">{report.overall}</span>
              ) : (
                <span className="ml-1.5">· {report.dueWeek}. həftə</span>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
