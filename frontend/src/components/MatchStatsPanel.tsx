import { LANE_LABELS, type LaneDuel, type TeamStatLine } from '@/types'

/**
 * Both sides' numbers, one bar per line: the home side's share grows from the
 * left, the away side's from the right. Used for a played match and, updating
 * by the minute, for the live one.
 */
export function MatchStatsPanel({
  home,
  away,
  homeName,
  awayName,
}: {
  home: TeamStatLine
  away: TeamStatLine
  homeName: string
  awayName: string
}) {
  const rows: { label: string; home: number; away: number; format?: (v: number) => string }[] = [
    { label: 'Topa sahiblik', home: home.possession, away: away.possession, format: (v) => `${v}%` },
    { label: 'Zərbələr', home: home.shots, away: away.shots },
    { label: 'Qapıya zərbələr', home: home.shotsOnTarget, away: away.shotsOnTarget },
    { label: 'Gözlənilən qollar (xG)', home: home.xg, away: away.xg, format: (v) => v.toFixed(2) },
    { label: 'Künc zərbələri', home: home.corners, away: away.corners },
    { label: 'Standart vəziyyətdən qol', home: home.setPieceGoals, away: away.setPieceGoals },
    { label: 'Qapıçının xilasetmələri', home: home.saves, away: away.saves },
    { label: 'Qayda pozuntuları', home: home.fouls, away: away.fouls },
    { label: 'Sarı vərəqələr', home: home.yellowCards, away: away.yellowCards },
    { label: 'Qırmızı vərəqələr', home: home.redCards, away: away.redCards },
  ]

  return (
    <div className="rounded-lg border border-line bg-panel p-4">
      <div className="mb-3 flex justify-between text-xs font-semibold">
        <span className="truncate">{homeName}</span>
        <span className="truncate text-right">{awayName}</span>
      </div>
      <ul className="space-y-2.5">
        {rows.map((row) => (
          <StatRow key={row.label} {...row} />
        ))}
      </ul>
      <LaneShares home={home} away={away} />
    </div>
  )
}

function StatRow({
  label,
  home,
  away,
  format = (v) => String(v),
}: {
  label: string
  home: number
  away: number
  format?: (v: number) => string
}) {
  const total = home + away
  const homeShare = total === 0 ? 50 : (home / total) * 100

  return (
    <li>
      <div className="mb-1 flex items-center justify-between text-sm">
        <span className={`tabular-nums ${home > away ? 'font-bold' : ''}`}>{format(home)}</span>
        <span className="text-xs text-muted">{label}</span>
        <span className={`tabular-nums ${away > home ? 'font-bold' : ''}`}>{format(away)}</span>
      </div>
      <div className="flex h-1.5 overflow-hidden rounded-full bg-bg">
        <div className="bg-accent" style={{ width: `${homeShare}%` }} />
        <div className="bg-draw/70" style={{ width: `${100 - homeShare}%` }} />
      </div>
    </li>
  )
}

/** Where each side's attacks came from: down its left, through the middle, down its right. */
function LaneShares({ home, away }: { home: TeamStatLine; away: TeamStatLine }) {
  const share = (lanes: number[]) => {
    const total = lanes.reduce((a, b) => a + b, 0)
    return lanes.map((v) => (total === 0 ? 0 : Math.round((v / total) * 100)))
  }
  const h = share(home.attacksByLane)
  const a = share(away.attacksByLane)

  return (
    <div className="mt-4 border-t border-line pt-3">
      <p className="mb-2 text-xs text-muted">Hücumlar haradan gəldi</p>
      <div className="grid grid-cols-3 gap-2 text-center text-xs">
        {[0, 1, 2].map((i) => (
          <div key={i} className="rounded-md bg-bg px-2 py-1.5">
            <p className="text-muted">{LANE_LABELS[i as 0 | 1 | 2]}</p>
            <p className="mt-0.5 tabular-nums">
              <span className="text-accent">{h[i]}%</span>
              <span className="text-muted"> · </span>
              <span className="text-draw">{a[i]}%</span>
            </p>
          </div>
        ))}
      </div>
    </div>
  )
}

/**
 * How each channel is going right now in a live match: the chance an attack
 * down it gets through. The home side's left meets the away side's right, so
 * the away figures are shown mirrored, opposite the channel they attack.
 */
export function LaneDuelPanel({
  lanes,
  homeName,
  awayName,
}: {
  lanes: LaneDuel[]
  homeName: string
  awayName: string
}) {
  const byLane = new Map(lanes.map((l) => [l.lane, l]))
  const mirrored = { 0: 2, 1: 1, 2: 0 } as const

  return (
    <div className="rounded-lg border border-line bg-panel p-4">
      <p className="mb-1 text-sm font-semibold">Zonalarda üstünlük</p>
      <p className="mb-3 text-xs text-muted">
        Hücumun bu zonadan keçmə şansı. Oyunçu dəyişəndə, yorulanda və ya taktika dəyişəndə dəyişir.
      </p>
      <div className="grid grid-cols-3 gap-2 text-center text-xs">
        {([0, 1, 2] as const).map((lane) => {
          const homeDuel = byLane.get(lane)
          const awayDuel = byLane.get(mirrored[lane])
          return (
            <div key={lane} className="rounded-md bg-bg px-2 py-2">
              <p className="text-muted">{LANE_LABELS[lane]}</p>
              <p className="mt-1 tabular-nums text-accent" title={homeName}>
                {homeDuel?.homeChance ?? 0}%
              </p>
              <p className="tabular-nums text-draw" title={awayName}>
                {awayDuel?.awayChance ?? 0}%
              </p>
            </div>
          )
        })}
      </div>
      <div className="mt-2 flex justify-between text-[0.65rem] text-muted">
        <span className="text-accent">{homeName} hücumu</span>
        <span className="text-draw">{awayName} hücumu</span>
      </div>
    </div>
  )
}
