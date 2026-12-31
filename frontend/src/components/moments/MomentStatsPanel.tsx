import { useQuery } from '@tanstack/react-query'

import { seasonApi } from '@/api/endpoints'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'

const percent = (share: number | null) => (share == null ? '—' : `${Math.round(share * 100)}%`)

/**
 * The manager's own record in the decisive moments this season: the strikes he
 * took and scored, the kicks against him he faced and kept out, match by match.
 */
export function MomentStatsPanel({ seasonId }: { seasonId: string }) {
  const record = useQuery({
    queryKey: ['moments', seasonId],
    queryFn: () => seasonApi.moments(seasonId),
  })

  if (record.isPending) return <Spinner />
  if (record.isError) return <ErrorNote error={record.error} />

  const r = record.data

  return (
    <section className="mb-6 rounded-lg border border-accent/40 bg-panel p-4">
      <h3 className="card-title">Həlledici anlar</h3>
      <p className="mt-0.5 text-xs text-muted">
        Canlı matçlarda özünüzün oynadığınız anlar. Penalti seriyasının zərbələri də sayılır.
      </p>

      {r.matches === 0 ? (
        <div className="mt-3">
          <EmptyNote>Bu mövsüm hələ həlledici an oynamamısınız.</EmptyNote>
        </div>
      ) : (
        <>
          <div className="mt-4 grid grid-cols-2 gap-3 lg:grid-cols-4">
            <Tile label="Vurduğunuz zərbə" value={r.taken} />
            <Tile label="Qol" value={`${r.scored} · ${percent(r.scoredShare)}`} />
            <Tile label="Rəqibin penaltisi" value={r.faced} />
            <Tile label="Dayandırılan" value={`${r.saved} · ${percent(r.savedShare)}`} />
          </div>

          <table className="mt-4 w-full text-sm">
            <thead className="text-xs text-muted">
              <tr>
                <th className="px-2 py-1.5 text-left font-medium">Həftə</th>
                <th className="px-2 py-1.5 text-left font-medium">Rəqib</th>
                <th className="px-2 py-1.5 text-right font-medium">Qol / zərbə</th>
                <th className="px-2 py-1.5 text-right font-medium">Dayandırılan / penalti</th>
              </tr>
            </thead>
            <tbody>
              {r.byMatch.map((m) => (
                <tr key={m.matchId} className="border-t border-line/60">
                  <td className="px-2 py-1.5 text-muted">{m.week}</td>
                  <td className="px-2 py-1.5">
                    {m.opponent}
                    <span className="text-xs text-muted"> ({m.home ? 'ev' : 'səfər'})</span>
                  </td>
                  <td className="px-2 py-1.5 text-right tabular-nums">
                    {m.taken > 0 ? `${m.scored}/${m.taken}` : '—'}
                  </td>
                  <td className="px-2 py-1.5 text-right tabular-nums">
                    {m.faced > 0 ? `${m.saved}/${m.faced}` : '—'}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </section>
  )
}

function Tile({ label, value }: { label: string; value: string | number }) {
  return (
    <div className="rounded-md border border-line bg-bg px-3 py-2.5">
      <p className="text-xs text-muted">{label}</p>
      <p className="mt-0.5 font-pitch text-xl font-black">{value}</p>
    </div>
  )
}
