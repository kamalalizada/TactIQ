import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router-dom'

import { domesticCupApi } from '@/api/endpoints'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { TieCard, tiesOf } from '@/pages/EuropePage'
import { CUP_ROUND_LABELS, type DomesticCup } from '@/types'
import { Icon } from '@/components/ui/Icon'

/**
 * Every country's cup. Ties are single matches on day 3 of the week, a draw
 * goes to penalties, and each round is drawn once the one before it is done.
 * The manager's own cup is shown first.
 */
export function DomesticCupsPage() {
  const { seasonId = '' } = useParams()
  const [picked, setPicked] = useState<string | null>(null)

  const cups = useQuery({
    queryKey: ['cups', seasonId],
    queryFn: () => domesticCupApi.list(seasonId),
  })

  if (cups.isPending) {
    return (
      <Shell>
        <Spinner />
      </Shell>
    )
  }

  if (cups.isError) {
    return (
      <Shell>
        <ErrorNote error={cups.error} />
      </Shell>
    )
  }

  if (cups.data.length === 0) {
    return (
      <Shell>
        <EmptyNote>
          Bu mövsümdə ölkə kubokları yoxdur. Onlar növbəti mövsümdən başlayacaq.
        </EmptyNote>
      </Shell>
    )
  }

  const ordered = [...cups.data].sort((a, b) => Number(b.userEntered) - Number(a.userEntered))
  const cup = ordered.find((c) => c.id === picked) ?? ordered[0]

  return (
    <Shell>
      <header className="mb-5 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h2 className="page-title">Ölkə kubokları</h2>
          <p className="mt-0.5 text-sm text-muted">
            Kubok matçları həftənin 3-cü günü tək oyunla keçirilir. Heç-heçədə penaltilər vurulur.
            Qalib növbəti mövsüm Avropa Liqasında oynayır.
          </p>
        </div>
        <label className="flex items-center gap-2 text-sm">
          <span className="text-muted">Kubok</span>
          <select
            value={cup.id}
            onChange={(e) => setPicked(e.target.value)}
            className="rounded-md border border-line bg-panel px-2 py-1.5"
          >
            {ordered.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </label>
      </header>

      <CupStatus cup={cup} />

      <div className={`grid gap-4 ${COLUMNS[cup.rounds.length] ?? 'lg:grid-cols-4'}`}>
        {cup.rounds.map((round) => {
          const ties = tiesOf(round.matches, round.round)

          return (
            <section key={round.round}>
              <h3 className="mb-1 text-center text-xs font-semibold tracking-wide text-muted uppercase">
                {CUP_ROUND_LABELS[round.round]}
              </h3>
              <p className="mb-2.5 text-center text-[0.65rem] text-muted">{round.week}-ci həftə</p>
              {ties.length === 0 ? (
                <div className="rounded-lg border border-dashed border-line py-8 text-center text-xs text-muted">
                  Hələ püşk atılmayıb
                </div>
              ) : (
                <div className="flex flex-col gap-3">
                  {ties.map((tie) => (
                    <TieCard key={tie.tieId} tie={tie} />
                  ))}
                </div>
              )}
            </section>
          )
        })}
      </div>
    </Shell>
  )
}

function CupStatus({ cup }: { cup: DomesticCup }) {
  if (cup.winnerTeamName) {
    return (
      <div className="mb-5 flex items-center gap-3 rounded-lg border border-draw/40 bg-draw/10 px-4 py-3">
        <Icon name="cup" size={20} className="text-draw" />
        <div>
          <p className="text-[0.65rem] tracking-wide text-muted uppercase">{cup.name} qalibi</p>
          <p className="font-bold text-draw">{cup.winnerTeamName}</p>
        </div>
      </div>
    )
  }

  return (
    <p className="mb-4 text-sm">
      {cup.currentRound !== null && (
        <>
          <span className="text-muted">İndiki mərhələ: </span>
          <span className="font-semibold">{CUP_ROUND_LABELS[cup.currentRound]}</span>
        </>
      )}
      {cup.userEntered && (
        <span className={`ml-3 ${cup.userStillIn ? 'text-win' : 'text-loss'}`}>
          {cup.userStillIn ? 'Klubunuz hələ kubokdadır' : 'Klubunuz kubokdan çıxıb'}
        </span>
      )}
    </p>
  )
}

/** One column per round: a cup with a second division's clubs has six. */
const COLUMNS: Record<number, string> = { 5: 'lg:grid-cols-5', 6: 'lg:grid-cols-6' }
