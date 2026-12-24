import { useEffect, useMemo, useRef, useState } from 'react'
import {
  shapeOf,
  framesFor,
  positionOf,
  separate,
  PITCH_LENGTH,
  PITCH_WIDTH,
  type Frame,
  type Point,
} from '@/lib/livePitch'
import { PlayerRole, type PitchPlayer, type PlayMoment } from '@/types'

interface Props {
  minute: number
  homeTeamId: string
  homeName: string
  awayName: string
  homePitch: PitchPlayer[]
  awayPitch: PitchPlayer[]
  moments: PlayMoment[]
  speed: number
}

const HOME_COLOUR = 'var(--color-accent)'
const AWAY_COLOUR = 'var(--color-draw)'
const KICK_OFF: Point = { x: PITCH_LENGTH / 2, y: PITCH_WIDTH / 2 }

/**
 * The live match drawn on a pitch. Each minute's moves arrive from the
 * engine step by step and are played back in order; when moves pile up, as
 * at a higher speed, the playback quickens so it keeps up with the match.
 */
export function LivePitch({ minute, homeTeamId, homeName, awayName, homePitch, awayPitch, moments, speed }: Props) {
  const homeSpots = useMemo(() => shapeOf(homePitch), [homePitch])
  const awaySpots = useMemo(() => shapeOf(awayPitch), [awayPitch])

  const [frame, setFrame] = useState<Frame | null>(null)
  const [moveMs, setMoveMs] = useState(300)

  const queue = useRef<Frame[]>([])
  const timer = useRef<number | null>(null)
  const lastMinute = useRef(-1)
  const speedRef = useRef(speed)
  speedRef.current = speed

  const advance = useRef<() => void>(() => {})
  advance.current = () => {
    const next = queue.current.shift()
    if (!next) {
      timer.current = null
      return
    }
    const backlog = queue.current.length
    const catchUp = backlog > 8 ? 3 : backlog > 4 ? 1.8 : 1
    const ms = next.ms / (Math.max(1, speedRef.current) * catchUp)
    setFrame(next)
    setMoveMs(Math.min(ms * 0.8, 650))
    timer.current = window.setTimeout(() => advance.current(), ms)
  }

  useEffect(() => {
    if (minute <= lastMinute.current) return
    lastMinute.current = minute
    if (moments.length === 0) return

    const names = new Map<string, string>()
    for (const p of [...homePitch, ...awayPitch]) names.set(p.id, p.name)
    const ctx = {
      homeTeamId,
      // Where a player stands in his moving shape with the ball at a point.
      spotOf: (id: string | null | undefined, ball: Point, homeAttacking: boolean) => {
        if (!id) return undefined
        const home = id in homeSpots
        const spot = home ? homeSpots[id] : awaySpots[id]
        if (!spot) return undefined
        const role = (home ? homePitch : awayPitch).find((p) => p.id === id)?.playedRole ?? PlayerRole.CM
        return positionOf(id, spot, home, role, { ms: 0, ball, active: [], homeAttacking })
      },
      nameOf: (id: string | null | undefined) => (id ? (names.get(id) ?? '') : ''),
    }

    for (const moment of moments) queue.current.push(...framesFor(moment, ctx))
    if (timer.current === null) advance.current()
  }, [minute, moments, homeTeamId, homePitch, awayPitch, homeSpots, awaySpots])

  useEffect(
    () => () => {
      if (timer.current !== null) window.clearTimeout(timer.current)
    },
    [],
  )

  const ball = frame?.ball ?? KICK_OFF

  // Everyone's place in this picture, eased apart where shirts would overlap.
  const raw: Record<string, Point> = {}
  for (const [players, spots, home] of [
    [homePitch, homeSpots, true],
    [awayPitch, awaySpots, false],
  ] as const) {
    for (const p of players) {
      const spot = spots[p.id]
      if (spot) raw[p.id] = positionOf(p.id, spot, home, p.playedRole, frame)
    }
  }
  const points = separate(raw, new Set(frame?.active ?? []))

  return (
    <section className="rounded-lg border border-line bg-panel p-4">
      <div className="mb-2 flex items-center justify-between text-xs">
        <span className="font-semibold" style={{ color: HOME_COLOUR }}>
          {homeName} →
        </span>
        <span className="font-semibold" style={{ color: AWAY_COLOUR }}>
          ← {awayName}
        </span>
      </div>

      <div className="relative">
        <svg
          viewBox={`-3 -2 ${PITCH_LENGTH + 6} ${PITCH_WIDTH + 4}`}
          className="block w-full rounded-md"
          role="img"
          aria-label="Canlı meydança"
        >
          <defs>
            <marker id="shot-arrow" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="4" markerHeight="4" orient="auto">
              <path d="M0,0 L10,5 L0,10 z" fill="#fff" />
            </marker>
          </defs>

          <Grass />

          {frame?.line && (
            <line
              x1={frame.line.from.x}
              y1={frame.line.from.y}
              x2={frame.line.to.x}
              y2={frame.line.to.y}
              stroke="#fff"
              strokeOpacity={frame.line.kind === 'pass' ? 0.7 : 0.95}
              strokeWidth={frame.line.kind === 'pass' ? 0.35 : 0.5}
              strokeDasharray={frame.line.kind === 'pass' ? '1.2 0.8' : undefined}
              markerEnd={frame.line.kind === 'shot' ? 'url(#shot-arrow)' : undefined}
            />
          )}

          <Side players={homePitch} points={points} colour={HOME_COLOUR} frame={frame} moveMs={moveMs} />
          <Side players={awayPitch} points={points} colour={AWAY_COLOUR} frame={frame} moveMs={moveMs} />

          <g style={{ transform: `translate(${ball.x}px, ${ball.y}px)`, transition: `transform ${moveMs}ms ease-in-out` }}>
            <circle r={0.95} fill="#fff" stroke="#111" strokeWidth={0.2} />
          </g>
        </svg>

        {frame?.goal && (
          <div className="pointer-events-none absolute inset-0 flex items-center justify-center">
            <span className="animate-pulse rounded-md bg-bg/80 px-5 py-2 text-3xl font-pitch font-black tracking-wide text-win">
              QOL!
            </span>
          </div>
        )}
      </div>

      <p className="mt-2 min-h-5 text-sm">
        <span className="mr-2 tabular-nums text-muted">{minute}'</span>
        {frame?.label ?? ''}
      </p>
    </section>
  )
}

function Side({
  players,
  points,
  colour,
  frame,
  moveMs,
}: {
  players: PitchPlayer[]
  points: Record<string, Point>
  colour: string
  frame: Frame | null
  moveMs: number
}) {
  const active = new Set(frame?.active ?? [])
  // Players drift a touch slower than the ball, so the ball leads the play.
  const drift = Math.max(250, Math.min(moveMs * 1.3, 900))

  return (
    <g>
      {players.map((p) => {
        const spot = points[p.id]
        if (!spot) return null
        const on = active.has(p.id)
        return (
          <g
            key={p.id}
            style={{ transform: `translate(${spot.x}px, ${spot.y}px)`, transition: `transform ${drift}ms ease-in-out` }}
          >
            <title>{p.name}</title>
            {on && <circle r={3} fill="none" stroke="#fff" strokeWidth={0.4} />}
            <circle r={2} fill={colour} stroke="#0f1419" strokeWidth={0.3} opacity={on || active.size === 0 ? 1 : 0.75} />
            <text y={0.65} textAnchor="middle" fontSize={1.9} fontWeight={700} fill="#0f1419">
              {p.shirtNumber}
            </text>
            {on && (
              <text y={-3.6} textAnchor="middle" fontSize={2.1} fontWeight={600} fill="#fff" stroke="#0f1419" strokeWidth={0.5} paintOrder="stroke">
                {shortName(p.name)}
              </text>
            )}
          </g>
        )
      })}
    </g>
  )
}

/** "Kylian Mbappé" becomes "Mbappé": the pitch has room for one word. */
function shortName(name: string): string {
  const parts = name.trim().split(/\s+/)
  return parts[parts.length - 1] ?? name
}

/** The pitch in metres: stripes, lines, boxes, spots and goals. */
function Grass() {
  const line = { stroke: '#fff', strokeOpacity: 0.55, strokeWidth: 0.3, fill: 'none' }
  const L = PITCH_LENGTH
  const W = PITCH_WIDTH
  const boxTop = (W - 40.32) / 2
  const sixTop = (W - 18.32) / 2
  const goalTop = (W - 7.32) / 2

  return (
    <g>
      {Array.from({ length: 10 }, (_, i) => (
        <rect key={i} x={(L / 10) * i} y={0} width={L / 10} height={W} fill={i % 2 ? '#173b29' : '#1a4230'} />
      ))}
      <rect x={0} y={0} width={L} height={W} {...line} />
      <line x1={L / 2} y1={0} x2={L / 2} y2={W} {...line} />
      <circle cx={L / 2} cy={W / 2} r={9.15} {...line} />
      <circle cx={L / 2} cy={W / 2} r={0.35} fill="#fff" fillOpacity={0.55} />

      {[0, 1].map((end) => {
        const flip = (x: number) => (end ? L - x : x)
        const boxX = end ? L - 16.5 : 0
        const sixX = end ? L - 5.5 : 0
        return (
          <g key={end}>
            <rect x={boxX} y={boxTop} width={16.5} height={40.32} {...line} />
            <rect x={sixX} y={sixTop} width={5.5} height={18.32} {...line} />
            <circle cx={flip(11)} cy={W / 2} r={0.35} fill="#fff" fillOpacity={0.55} />
            <rect x={end ? L : -2} y={goalTop} width={2} height={7.32} fill="#fff" fillOpacity={0.15} stroke="#fff" strokeWidth={0.3} />
          </g>
        )
      })}
    </g>
  )
}
