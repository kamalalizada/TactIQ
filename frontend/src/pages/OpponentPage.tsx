import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'

import { opponentApi, seasonApi } from '@/api/endpoints'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { INSTRUCTIONS, ROLE_LABELS, TacticalStyle, type OpponentReport, type ScoutAdvice } from '@/types'

const STYLE_LABEL: Record<TacticalStyle, string> = {
  [TacticalStyle.Defensive]: 'Müdafiə',
  [TacticalStyle.Balanced]: 'Balanslı',
  [TacticalStyle.Attacking]: 'Hücum',
}

const OUTCOME_TONE = {
  W: 'bg-win text-bg',
  D: 'bg-draw text-bg',
  L: 'bg-loss text-white',
} as const

/**
 * The report before the managed club's next match. The plan is the one the
 * computer manager makes against the eleven the manager has picked now, from
 * today's condition; a change of line-up can change it.
 */
export function OpponentPage() {
  const { seasonId = '' } = useParams()
  const report = useQuery({
    queryKey: ['opponent', seasonId],
    queryFn: () => opponentApi.next(seasonId),
    // The plan reads the manager's current eleven, which another page may have just changed.
    refetchOnMount: 'always',
  })

  return (
    <Shell wide>
      <header className="mb-5">
        <h2 className="page-title">Rəqib haqqında hesabat</h2>
        <p className="mt-0.5 text-sm text-muted">
          Rəqibin meneceri sizin indiki heyətinizə qarşı bu planı qurur. Heyəti dəyişsəniz, plan da dəyişə bilər.
        </p>
      </header>

      {report.isPending ? (
        <Spinner />
      ) : report.isError ? (
        <ErrorNote error={report.error} />
      ) : !report.data ? (
        <EmptyNote>Qarşıda matçınız yoxdur.</EmptyNote>
      ) : (
        <Report seasonId={seasonId} report={report.data} />
      )}
    </Shell>
  )
}

function Report({ seasonId, report }: { seasonId: string; report: OpponentReport }) {
  return (
    <div className="grid grid-cols-1 gap-4 lg:grid-cols-[minmax(0,1fr)_20rem]">
      <div className="space-y-4">
        <section className="glass-card flex items-center gap-4">
          <TeamCrest name={report.teamName} logoUrl={report.logoUrl} size="lg" />
          <div className="min-w-0">
            <Link to={`/seasons/${seasonId}/teams/${report.teamId}`} className="text-lg font-bold hover:text-accent">
              {report.teamName}
            </Link>
            <p className="text-sm text-muted">
              {report.competitionName} · {report.week}-ci həftə, {report.day}-ci gün ·{' '}
              {report.userIsHome ? 'evdə' : 'səfərdə'}
            </p>
          </div>
        </section>

        <section className="glass-card">
          <h3 className="mb-3 card-title">Gözlənilən plan</h3>
          <div className="mb-3 flex flex-wrap gap-2 text-xs">
            <Chip label="Sxem" value={report.formation} />
            <Chip label="Tərz" value={STYLE_LABEL[report.style]} />
            {INSTRUCTIONS.map((i) => (
              <Chip key={i.key} label={i.label} value={i.levels[report.instructions[i.key]]} />
            ))}
          </div>
          <ul className="space-y-2">
            {report.notes.map((note) => (
              <li key={note} className="rounded border border-line/60 bg-bg/40 px-3 py-2 text-sm">
                {note}
              </li>
            ))}
          </ul>
        </section>

        <AdviceCard seasonId={seasonId} report={report} />

        <section className="glass-card">
          <h3 className="mb-3 card-title">Gözlənilən ilk 11</h3>
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="text-left text-[0.7rem] uppercase text-muted">
                  <th className="py-1.5 pr-2 font-medium">#</th>
                  <th className="py-1.5 pr-2 font-medium">Oyunçu</th>
                  <th className="py-1.5 pr-2 font-medium">Mövqe</th>
                  <th className="py-1.5 pr-2 text-right font-medium">Reytinq</th>
                  <th className="py-1.5 text-right font-medium">Kondisiya</th>
                </tr>
              </thead>
              <tbody>
                {report.eleven.map(({ player, playedRole }) => (
                  <tr key={player.id} className="border-t border-line/50">
                    <td className="py-1.5 pr-2 text-muted">{player.shirtNumber}</td>
                    <td className="py-1.5 pr-2 font-medium">{player.name}</td>
                    <td className="py-1.5 pr-2 text-muted">{ROLE_LABELS[playedRole]}</td>
                    <td className="py-1.5 pr-2 text-right font-semibold">
                      {player.isEstimate ? `≈${player.overall}` : player.overall}
                    </td>
                    <td className="py-1.5 text-right text-muted">{player.condition}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {report.eleven.some((p) => p.player.isEstimate) && (
            <p className="mt-2 text-[0.7rem] text-muted">
              ≈ olan reytinqlər təxminidir: bu oyunçular sizin liqanızdan deyil. Dəqiq reytinqi skaut gətirir.
            </p>
          )}
        </section>
      </div>

      <aside className="space-y-4">
        <section className="glass-card">
          <h3 className="mb-2 card-title">Oynamayacaqlar</h3>
          {report.absent.length === 0 ? (
            <p className="text-sm text-muted">Hamı oynaya bilər.</p>
          ) : (
            <ul className="space-y-1 text-sm">
              {report.absent.map((p) => (
                <li key={p.id} className="flex justify-between gap-2">
                  <span className="truncate">{p.name}</span>
                  <span className="shrink-0 text-xs text-loss">
                    {p.matchesInjured > 0 ? `zədəli, ${p.matchesInjured} matç` : `cəzalı, ${p.matchesSuspended} matç`}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="glass-card">
          <h3 className="mb-2 card-title">Son nəticələr</h3>
          {report.recent.length === 0 ? (
            <p className="text-sm text-muted">Hələ oynamayıblar.</p>
          ) : (
            <ul className="space-y-1.5 text-sm">
              {report.recent.map((r) => (
                <li key={r.matchId} className="flex items-center gap-2">
                  <span
                    className={`grid h-5 w-5 shrink-0 place-items-center rounded-full text-[0.65rem] font-bold ${OUTCOME_TONE[r.outcome]}`}
                  >
                    {r.outcome === 'W' ? 'Q' : r.outcome === 'D' ? 'H' : 'M'}
                  </span>
                  <span className="min-w-0 flex-1 truncate">
                    {r.home ? '' : '@ '}
                    {r.opponentName}
                  </span>
                  <span className="shrink-0 font-semibold">
                    {r.goalsFor}:{r.goalsAgainst}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="glass-card">
          <h3 className="mb-2 card-title">Bombardirləri</h3>
          {report.scorers.length === 0 ? (
            <p className="text-sm text-muted">Bu mövsüm hələ qol vurmayıblar.</p>
          ) : (
            <ul className="space-y-1 text-sm">
              {report.scorers.map((s) => (
                <li key={s.playerId} className="flex justify-between gap-2">
                  <span className="truncate">{s.name}</span>
                  <span className="shrink-0 font-semibold">{s.goals}</span>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="glass-card">
          <h3 className="mb-2 card-title">Bu mövsüm aranızda</h3>
          <p className="text-sm">
            <span className="text-win">{report.meetingsWon} qələbə</span> ·{' '}
            <span className="text-draw">{report.meetingsDrawn} heç-heçə</span> ·{' '}
            <span className="text-loss">{report.meetingsLost} məğlubiyyət</span>
          </p>
        </section>
      </aside>
    </div>
  )
}

function AdviceCard({ seasonId, report }: { seasonId: string; report: OpponentReport }) {
  const queryClient = useQueryClient()
  const scout = useQuery({
    queryKey: ['opponent-advice', seasonId, report.matchId, report.ownInstructions],
    queryFn: () => opponentApi.advice(seasonId),
    staleTime: Infinity,
  })
  const apply = useMutation({
    mutationFn: (advice: ScoutAdvice) =>
      seasonApi.setInstructions(seasonId, {
        ...report.ownInstructions,
        [advice.instruction]: advice.level,
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['opponent', seasonId] })
      queryClient.invalidateQueries({
        queryKey: ['opponent-advice', seasonId],
      })
      queryClient.invalidateQueries({ queryKey: ['teams', seasonId] })
    },
  })

  return (
    <section className="glass-card">
      <h3 className="mb-1 card-title">Skautun tövsiyəsi</h3>
      <p className="mb-3 text-xs text-muted">
        Skaut bu matçı indiki taktikanızla və hər göstərişi dəyişərək dəfələrlə oynadıb. Burada yalnız nəticəni aydın
        yaxşılaşdıran dəyişikliklər var. Taktika yalnız canlı oynanan matçda sizin seçiminizdir.
      </p>
      {scout.isPending ? (
        <p className="text-sm text-muted">Skaut matçı oynadır…</p>
      ) : scout.isError ? (
        <ErrorNote error={scout.error} />
      ) : !scout.data || scout.data.advice.length === 0 ? (
        <p className="text-sm text-muted">
          Taktikanız bu rəqibə qarşı yaxşıdır: skaut aydın üstünlük verən dəyişiklik tapmadı.
        </p>
      ) : (
        <ul className="space-y-2">
          {scout.data.advice.map((advice) => {
            const instruction = INSTRUCTIONS.find((i) => i.key === advice.instruction)
            return (
              <li
                key={advice.instruction}
                className="flex flex-wrap items-center justify-between gap-3 rounded border border-line/60 bg-bg/40 px-3 py-2"
              >
                <div className="min-w-0 flex-1">
                  <p className="text-sm">{advice.text}</p>
                  {instruction && (
                    <p className="mt-0.5 text-xs text-muted">
                      {instruction.label}: {instruction.levels[report.ownInstructions[advice.instruction]]} →{' '}
                      {instruction.levels[advice.level]}
                    </p>
                  )}
                </div>
                <button
                  type="button"
                  disabled={apply.isPending}
                  onClick={() => apply.mutate(advice)}
                  className="rounded-md bg-chalk px-2.5 py-1 text-xs font-semibold text-[#0a0e13] transition hover:brightness-110 disabled:opacity-50"
                >
                  Tətbiq et
                </button>
              </li>
            )
          })}
        </ul>
      )}
      {apply.isError && (
        <div className="mt-3">
          <ErrorNote error={apply.error} />
        </div>
      )}
    </section>
  )
}

function Chip({ label, value }: { label: string; value: string }) {
  return (
    <span className="rounded border border-line bg-bg/50 px-2 py-1">
      <span className="text-muted">{label}:</span> <span className="font-semibold">{value}</span>
    </span>
  )
}
