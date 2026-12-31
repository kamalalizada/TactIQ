import { useEffect, useState } from 'react'

import { LiveMatchStatus, ROLE_LABELS, ShotOutcome, type LiveState, type ShootoutTaker } from '@/types'

/**
 * The shoot-out of a level tie (docs/decisions.md, Q33): first the manager's
 * order of takers, twenty seconds to set it, then each side's kicks as they
 * go in or not. The kicks themselves are decisive moments, played on the
 * goal screen.
 */
export function ShootoutPanel({
  state,
  pending,
  onOrder,
}: {
  state: LiveState
  pending: boolean
  onOrder: (playerIds: string[]) => void
}) {
  const shootout = state.shootout
  if (!shootout) return null

  return (
    <section className="mt-4 rounded-lg border border-accent/40 bg-panel p-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h3 className="card-title">Penalti seriyası</h3>
        <span className="font-pitch text-2xl font-black">
          {shootout.homeScore} <span className="text-muted">–</span> {shootout.awayScore}
        </span>
      </div>

      <div className="mt-3 space-y-2">
        <KickRow name={state.homeTeamName} teamId={state.homeTeamId} state={state} />
        <KickRow name={state.awayTeamName} teamId={state.awayTeamId} state={state} />
      </div>

      {shootout.over && shootout.winnerId && (
        <p className="mt-3 text-sm font-semibold text-win">
          {shootout.winnerId === state.homeTeamId ? state.homeTeamName : state.awayTeamName} seriyanı
          qazandı.
        </p>
      )}

      {shootout.choosingOrder && (
        <OrderPicker
          order={shootout.order}
          secondsLeft={shootout.orderSecondsLeft ?? null}
          paused={state.status !== LiveMatchStatus.PenaltyOrder}
          pending={pending}
          onConfirm={onOrder}
        />
      )}
    </section>
  )
}

/** One side's kicks: a filled circle for each in, a crossed one for each missed, then the ones to come. */
function KickRow({ name, teamId, state }: { name: string; teamId: string; state: LiveState }) {
  const kicks = (state.shootout?.kicks ?? []).filter((k) => k.teamId === teamId)
  const toCome = Math.max(0, 5 - kicks.length)

  return (
    <div className="flex items-center gap-3">
      <span className="w-32 truncate text-sm font-semibold sm:w-44">{name}</span>
      <div className="flex flex-wrap gap-1.5">
        {kicks.map((kick, i) => (
          <span
            key={i}
            title={kick.playerName}
            className={`flex h-6 w-6 items-center justify-center rounded-full text-[0.65rem] font-bold ${
              kick.outcome === ShotOutcome.Goal ? 'bg-win text-bg' : 'bg-loss/80 text-white'
            }`}
          >
            {kick.outcome === ShotOutcome.Goal ? '✓' : '✕'}
          </span>
        ))}
        {Array.from({ length: toCome }, (_, i) => (
          <span key={`c${i}`} className="h-6 w-6 rounded-full border border-line" />
        ))}
      </div>
    </div>
  )
}

/**
 * The order of takers: the game suggests one, the manager moves men up and
 * down and confirms. Whoever he does not move kicks in the suggested place.
 */
function OrderPicker({
  order,
  secondsLeft,
  paused,
  pending,
  onConfirm,
}: {
  order: ShootoutTaker[]
  secondsLeft: number | null
  paused: boolean
  pending: boolean
  onConfirm: (playerIds: string[]) => void
}) {
  const [list, setList] = useState(order)
  const [left, setLeft] = useState(secondsLeft)

  useEffect(() => {
    setLeft(secondsLeft)
    if (secondsLeft == null || paused) return
    const started = performance.now()
    const id = window.setInterval(
      () => setLeft(Math.max(0, secondsLeft - (performance.now() - started) / 1000)),
      200,
    )
    return () => window.clearInterval(id)
  }, [secondsLeft, paused])

  const move = (index: number, by: number) => {
    const target = index + by
    if (target < 0 || target >= list.length) return
    const next = [...list]
    ;[next[index], next[target]] = [next[target], next[index]]
    setList(next)
  }

  return (
    <div className="mt-4 rounded-md border border-line bg-bg p-3">
      <div className="flex items-center justify-between gap-3">
        <p className="text-sm font-semibold">Vuranların sırasını seçin</p>
        {left != null && (
          <span className="font-pitch text-lg font-black text-accent">{Math.ceil(left)}</span>
        )}
      </div>
      <p className="mt-0.5 text-xs text-muted">
        İlk beş nəfər əsas zərbələri vurur. Seçməsəniz, oyunun təklif etdiyi sıra qalacaq.
      </p>

      <ol className="mt-3 space-y-1">
        {list.map((taker, i) => (
          <li
            key={taker.playerId}
            className={`flex items-center gap-2 rounded px-2 py-1 text-sm ${i < 5 ? 'bg-accent/10' : ''}`}
          >
            <span className="w-5 text-right font-mono text-xs text-muted">{i + 1}</span>
            <span className="w-10 text-xs font-semibold text-muted">{ROLE_LABELS[taker.role]}</span>
            <span className="min-w-0 flex-1 truncate">
              #{taker.shirtNumber} {taker.name}
            </span>
            <span className="text-xs text-muted" title="Zərbə">
              {taker.shooting}
            </span>
            <button
              type="button"
              className="rounded border border-line px-1.5 text-xs disabled:opacity-30"
              disabled={i === 0}
              aria-label="Yuxarı"
              onClick={() => move(i, -1)}
            >
              ▲
            </button>
            <button
              type="button"
              className="rounded border border-line px-1.5 text-xs disabled:opacity-30"
              disabled={i === list.length - 1}
              aria-label="Aşağı"
              onClick={() => move(i, 1)}
            >
              ▼
            </button>
          </li>
        ))}
      </ol>

      <button
        type="button"
        className="btn-primary mt-3 w-full"
        disabled={pending}
        onClick={() => onConfirm(list.map((t) => t.playerId))}
      >
        {pending ? 'Göndərilir…' : 'Sıranı təsdiqlə'}
      </button>
    </div>
  )
}
