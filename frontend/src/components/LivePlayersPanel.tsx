import { Position, ROLE_LABELS, type LivePlayer } from '@/types'

const POSITION_ORDER: Position[] = [Position.GK, Position.DEF, Position.MID, Position.FWD]

/** Stamina below which a man is flagged as running out of legs. */
const TIRED_BELOW = 60

/**
 * The manager's men as the match stands: who is on, what each has left in
 * his legs, who is on a booking, who is lost to injury or a red card. It is
 * what a manager reads on the touchline before he makes a change.
 */
export function LivePlayersPanel({
  squad,
  canSubstitute,
  onSubstitute,
}: {
  squad: LivePlayer[]
  canSubstitute: boolean
  onSubstitute: () => void
}) {
  const onPitch = squad
    .filter((player) => player.onPitch)
    .sort(
      (a, b) =>
        POSITION_ORDER.indexOf(a.position) - POSITION_ORDER.indexOf(b.position) ||
        a.shirtNumber - b.shirtNumber,
    )
  const lost = squad.filter((player) => !player.onPitch && (player.sentOff || player.injured))
  const tired = onPitch.filter((player) => player.stamina < TIRED_BELOW).length

  return (
    <section className="rounded-lg border border-line bg-panel p-4">
      <header className="mb-3 flex items-baseline justify-between gap-2">
        <h3 className="card-title">Meydandakılar</h3>
        {tired > 0 && <span className="text-xs text-loss">{tired} oyunçu yorulub</span>}
      </header>

      <ul className="space-y-1.5">
        {onPitch.map((player) => (
          <li key={player.id} className="flex items-center gap-2 text-xs">
            <span className="w-8 shrink-0 font-mono text-[0.6rem] text-muted">
              {ROLE_LABELS[player.playedRole]}
            </span>
            <span className="min-w-0 flex-1 truncate">{player.name}</span>
            {player.yellowCards > 0 && (
              <span
                aria-label="Sarı vərəqə"
                title="Sarı vərəqəsi var: ikincisi qırmızıdır"
                className="h-3 w-2 shrink-0 rounded-[1px] bg-draw"
              />
            )}
            <span className="flex w-16 shrink-0 items-center gap-1" title={`Qalan güc ${player.stamina}%`}>
              <span className="h-1 flex-1 overflow-hidden rounded-full bg-bg">
                <span
                  className={`block h-full ${staminaTone(player.stamina)}`}
                  style={{ width: `${player.stamina}%` }}
                />
              </span>
              <span className="w-5 text-right text-[0.6rem] text-muted tabular-nums">{player.stamina}</span>
            </span>
          </li>
        ))}
      </ul>

      {lost.length > 0 && (
        <ul className="mt-3 space-y-1 border-t border-line/60 pt-3 text-xs text-loss">
          {lost.map((player) => (
            <li key={player.id} className="flex justify-between gap-2">
              <span className="truncate">{player.name}</span>
              <span className="shrink-0">{player.sentOff ? 'qovuldu' : 'zədələndi'}</span>
            </li>
          ))}
        </ul>
      )}

      {canSubstitute && (
        <button type="button" className="btn-ghost mt-4 w-full" onClick={onSubstitute}>
          Oyunçu əvəz et
        </button>
      )}
    </section>
  )
}

function staminaTone(stamina: number): string {
  return stamina >= 75 ? 'bg-win' : stamina >= TIRED_BELOW ? 'bg-draw' : 'bg-loss'
}
