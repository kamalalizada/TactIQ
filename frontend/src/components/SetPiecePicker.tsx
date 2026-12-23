import { Position, type Player } from '@/types'

export interface SetPieceTakers {
  cornerTakerId: string | null
  freeKickTakerId: string | null
  penaltyTakerId: string | null
}

type Key = keyof SetPieceTakers

/**
 * The engine's own choice when no taker is named, mirrored from
 * AttackResolver.SetPieces.cs: the best passer for corners, the best striker
 * of a ball for free kicks, the best finisher for penalties.
 */
const JOBS: { key: Key; label: string; score: (p: Player) => number }[] = [
  { key: 'cornerTakerId', label: 'Künc zərbəsi', score: (p) => p.passing },
  { key: 'freeKickTakerId', label: 'Cərimə zərbəsi', score: (p) => p.shooting * 0.6 + p.passing * 0.4 },
  { key: 'penaltyTakerId', label: 'Penalti', score: (p) => p.shooting },
]

/**
 * Who takes the managed club's set pieces. A named man takes them while he
 * is on the pitch; otherwise, or with no name, the best man for the job does.
 */
export function SetPiecePicker({
  players,
  value,
  onChange,
  disabled = false,
}: {
  players: Player[]
  value: SetPieceTakers
  onChange: (next: SetPieceTakers) => void
  disabled?: boolean
}) {
  const outfield = players
    .filter((p) => p.position !== Position.GK)
    .sort((a, b) => Number(b.isStarter) - Number(a.isStarter) || a.shirtNumber - b.shirtNumber)
  const starters = outfield.filter((p) => p.isStarter)

  return (
    <div className="space-y-2">
      {JOBS.map((job) => {
        const best = [...starters].sort((a, b) => job.score(b) - job.score(a))[0]
        const named = outfield.find((p) => p.id === value[job.key])
        return (
          <label key={job.key} className="flex items-center justify-between gap-2 text-xs">
            <span className="shrink-0 text-muted">{job.label}</span>
            <select
              value={named?.id ?? ''}
              disabled={disabled}
              onChange={(e) => onChange({ ...value, [job.key]: e.target.value || null })}
              className="min-w-0 max-w-[11rem] flex-1 rounded border border-line bg-bg px-2 py-1 text-xs text-ink outline-none focus:border-accent disabled:opacity-40"
            >
              <option value="">Avtomatik{best ? ` (${best.name})` : ''}</option>
              {outfield.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.shirtNumber}. {p.name}
                  {p.isStarter ? '' : ' · ehtiyat'}
                </option>
              ))}
            </select>
          </label>
        )
      })}
      <p className="text-[0.7rem] text-muted">
        Seçilən oyunçu meydanda deyilsə, zərbəni o işin ən yaxşısı vurur.
      </p>
    </div>
  )
}
