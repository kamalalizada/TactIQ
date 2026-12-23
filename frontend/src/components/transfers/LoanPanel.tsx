import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'

import { loanApi } from '@/api/endpoints'
import { PositionBadge } from '@/components/ui/Badge'
import type { Loan, LoanResult, Player } from '@/types'

/** Up to this age a player can go out on loan; mirrors `Transfers/Loans.cs`. */
export const LOAN_MAX_AGE = 23

/** Refreshes everything a loan changes: both squads, the market and the news. */
export function useLoanRefresh(seasonId: string) {
  const queryClient = useQueryClient()
  return () => {
    for (const key of ['teams', 'loans', 'transfer-market', 'transfer-history', 'news', 'news-unread']) {
      queryClient.invalidateQueries({ queryKey: [key, seasonId] })
    }
  }
}

/** What came of a loan request, shown until the manager dismisses it. */
export function LoanOutcome({ result, onDismiss }: { result: LoanResult; onDismiss: () => void }) {
  return (
    <p
      className={`mb-4 flex flex-wrap items-center gap-2 rounded-lg border px-4 py-3 text-sm ${
        result.agreed ? 'border-win/30 bg-win/10 text-win' : 'border-draw/30 bg-draw/10 text-draw'
      }`}
    >
      <span>{result.message}</span>
      <button type="button" onClick={onDismiss} className="ml-auto text-xs text-muted underline hover:text-ink">
        bağla
      </button>
    </p>
  )
}

/**
 * Sends a young player of the manager's out for the season. The game finds
 * the strongest club whose eleven he would walk into.
 */
export function LendPlayer({ seasonId, player }: { seasonId: string; player: Player }) {
  const refresh = useLoanRefresh(seasonId)
  const [result, setResult] = useState<LoanResult | null>(null)

  const lend = useMutation({
    mutationFn: () => loanApi.lend(seasonId, player.id),
    onSuccess: (outcome) => {
      setResult(outcome)
      if (outcome.agreed) refresh()
    },
  })

  if (player.loanedFromTeamId || player.age > LOAN_MAX_AGE) return null

  return (
    <section data-pick className="rounded-lg border border-line bg-panel p-4">
      <h3 className="mb-1 card-title">İcarə</h3>
      <p className="mb-3 text-[0.7rem] text-muted">
        Mövsümün sonunadək onu əsas heyətdə oynadacaq kluba göndərin. Oynayan gənc daha tez
        inkişaf edir; ehtiyatda oturan isə yerində sayır.
      </p>
      <button
        type="button"
        onClick={() => lend.mutate()}
        disabled={lend.isPending}
        className="rounded-lg border border-violet px-4 py-2 text-sm font-semibold text-ink transition-colors hover:bg-violet/15 disabled:opacity-50"
      >
        {lend.isPending ? 'Klub axtarılır…' : `${player.name} icarəyə ver`}
      </button>
      {result && (
        <p className={`mt-2 text-xs ${result.agreed ? 'text-win' : 'text-draw'}`}>{result.message}</p>
      )}
      {lend.isError && <p className="mt-2 text-xs text-loss">{(lend.error as Error).message}</p>}
    </section>
  )
}

/** Who the club has out on loan and who it has borrowed, with their matches this season. */
export function LoansList({ seasonId }: { seasonId: string }) {
  const loans = useQuery({
    queryKey: ['loans', seasonId],
    queryFn: () => loanApi.get(seasonId),
  })

  if (!loans.data || (loans.data.lent.length === 0 && loans.data.borrowed.length === 0)) return null

  return (
    <section className="rounded-lg border border-line bg-panel p-4">
      <h3 className="mb-2 card-title">İcarələr</h3>
      <LoanGroup title="İcarəyə verilənlər" loans={loans.data.lent} />
      <LoanGroup title="İcarəyə götürülənlər" loans={loans.data.borrowed} />
      <p className="mt-2 text-[0.7rem] text-muted">Hamısı mövsümün sonunda öz klubuna qayıdır.</p>
    </section>
  )
}

function LoanGroup({ title, loans }: { title: string; loans: Loan[] }) {
  if (loans.length === 0) return null

  return (
    <div className="mb-2">
      <p className="mb-1 text-[0.7rem] tracking-wide text-muted uppercase">{title}</p>
      <ul className="space-y-1">
        {loans.map((loan) => (
          <li key={loan.playerId} className="flex items-center gap-2 text-xs">
            <PositionBadge position={loan.position} />
            <span className="min-w-0 flex-1 truncate font-medium">
              {loan.name} <span className="text-muted">· {loan.age} yaş · {loan.overall}</span>
            </span>
            <span className="truncate text-muted">{loan.otherClub}</span>
            <span className="w-14 shrink-0 text-right font-semibold">{loan.appearances} matç</span>
          </li>
        ))}
      </ul>
    </div>
  )
}
