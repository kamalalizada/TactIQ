import { roleSpots, type Spot } from '@/lib/pitch'
import { PlayerRole } from '@/types'
import {
  Lane,
  PlayStepKind,
  ShotKind,
  ShotOutcome,
  type PitchPlayer,
  type PlayMoment,
  type PlayStep,
} from '@/types'

/**
 * The live pitch, drawn sideways: the home side attacks left to right. A
 * point is in metres on a 105 × 68 pitch, `x` along it from the home goal
 * line, `y` across it from the top touchline.
 */
export interface Point {
  x: number
  y: number
}

export const PITCH_LENGTH = 105
export const PITCH_WIDTH = 68

/** One picture in the playback of a move. */
export interface Frame {
  /** How long this picture holds at 1x, before speed is applied. */
  ms: number
  ball: Point
  /** A pass or a shot drawn as a line. */
  line?: { from: Point; to: Point; kind: 'pass' | 'shot' }
  /** Players to pick out, with their names shown. */
  active: string[]
  label?: string
  goal?: boolean
  /** Back to the kick-off shape, after a goal. */
  reset?: boolean
  /** A dead ball into the box: the big men go up, the defence packs its area. */
  setPiece?: boolean
  /** Whose move it is, for the movement layer. */
  homeAttacking: boolean
}

/**
 * Converts a spot as a side sees it — `x` across from its own left touchline,
 * `y` up from its own goal line, both 0–100 — to the sideways pitch.
 */
export function toPitch(spot: Spot, home: boolean): Point {
  const along = home ? spot.y : 100 - spot.y
  const across = home ? spot.x : 100 - spot.x
  return { x: (along / 100) * PITCH_LENGTH, y: (across / 100) * PITCH_WIDTH }
}

/** Each player's place in his side's shape, as his side sees it. */
export function shapeOf(players: PitchPlayer[]): Record<string, Spot> {
  return roleSpots(players.map((p) => ({ id: p.id, role: p.playedRole })))
}

/** Across the pitch from the attacking side's own left, per channel. */
const LANE_ACROSS: Record<Lane, number> = { [Lane.Left]: 18, [Lane.Centre]: 50, [Lane.Right]: 82 }
/** Where a shot is struck from in each channel: wide men come inside to shoot. */
const SHOT_ACROSS: Record<Lane, number> = { [Lane.Left]: 34, [Lane.Centre]: 50, [Lane.Right]: 66 }

export interface MomentContext {
  homeTeamId: string
  /** Where a player stands with the ball at a point; undefined for someone no longer on the pitch. */
  spotOf: (id: string | null | undefined, ball: Point, homeAttacking: boolean) => Point | undefined
  nameOf: (id: string | null | undefined) => string
}

const xgText = (xg: number | null | undefined) => (xg == null ? '' : ` · xG ${xg.toFixed(2)}`)

/**
 * Turns a move the engine played into pictures. Every picture comes from a
 * recorded step: the channel, who won the ball, who crossed, who shot, how it
 * ended. Only where on the grass a thing happened is drawn from the channel
 * and the kind of step, since the engine does not track the ball's position.
 */
export function framesFor(moment: PlayMoment, ctx: MomentContext): Frame[] {
  const home = moment.teamId === ctx.homeTeamId
  const at = (across: number, up: number) => toPitch({ x: across, y: up }, home)
  const name = ctx.nameOf
  const frames: Frame[] = []
  const push = (frame: Omit<Frame, 'homeAttacking'>) => frames.push({ ...frame, homeAttacking: home })

  // The move begins with the ball carried into the channel.
  let ball = at(LANE_ACROSS[moment.lane], 58)
  push({ ms: 350, ball, active: [] })

  let previous: PlayStep | undefined

  for (const step of moment.steps) {
    switch (step.kind) {
      case PlayStepKind.Tackle: {
        ball = ctx.spotOf(step.playerId, ball, home) ?? at(LANE_ACROSS[moment.lane], 70)
        push({ ms: 500, ball, active: idList(step.playerId), label: `${name(step.playerId)} topu aldı` })
        break
      }
      case PlayStepKind.Foul: {
        ball = at(LANE_ACROSS[moment.lane], 72)
        push({ ms: 550, ball, active: idList(step.playerId), label: `Fol: ${name(step.playerId)}` })
        break
      }
      case PlayStepKind.YellowCard:
        push({ ms: 700, ball, active: idList(step.playerId), label: `Sarı vərəqə: ${name(step.playerId)}` })
        break
      case PlayStepKind.RedCard:
        push({ ms: 900, ball, active: idList(step.playerId), label: `Qırmızı vərəqə: ${name(step.playerId)}` })
        break
      case PlayStepKind.Injury:
        push({ ms: 700, ball, active: idList(step.playerId), label: `${name(step.playerId)} zədələndi` })
        break
      case PlayStepKind.Cross: {
        const wide = moment.lane === Lane.Right ? 94 : 6
        ball = at(wide, 86)
        push({ ms: 500, ball, active: idList(step.playerId), label: `${name(step.playerId)} ötürür` })
        break
      }
      case PlayStepKind.Corner: {
        // A corner won through the middle goes to either flag; the minute picks one.
        const flag = moment.lane === Lane.Left ? 0 : moment.lane === Lane.Right ? 100 : moment.minute % 2 ? 0 : 100
        ball = at(flag, 100)
        push({ ms: 750, ball, active: idList(step.playerId), label: `Künc zərbəsi: ${name(step.playerId)}`, setPiece: true })
        break
      }
      case PlayStepKind.FreeKick: {
        ball = at(LANE_ACROSS[moment.lane], 76)
        // Swung in unless the next step is the taker shooting himself.
        const next = moment.steps[moment.steps.indexOf(step) + 1]
        const direct = next?.kind === PlayStepKind.Shot && next.shot === ShotKind.FreeKick
        push({ ms: 750, ball, active: idList(step.playerId), label: `Cərimə zərbəsi: ${name(step.playerId)}`, setPiece: !direct })
        break
      }
      case PlayStepKind.Penalty: {
        ball = at(50, 89)
        push({
          ms: 1100,
          ball,
          active: idList(step.playerId),
          label: `Penalti! ${name(step.opponentId)} fol etdi`,
        })
        break
      }
      case PlayStepKind.Cleared: {
        push({ ms: 400, ball: at(50, 92), active: [], setPiece: true })
        ball = at(50, 68)
        push({ ms: 450, ball, active: [], label: 'Top uzaqlaşdırıldı' })
        break
      }
      case PlayStepKind.OwnGoal: {
        push({ ms: 1800, ball: at(50, 101), active: idList(step.playerId), label: `Öz qapısına qol: ${name(step.playerId)}`, goal: true })
        push(KICK_OFF_FRAME)
        ball = CENTRE
        break
      }
      case PlayStepKind.Shot: {
        ball = shotFrames(step, previous, moment, ctx, ball, at, push)
        break
      }
    }
    previous = step
  }

  return frames
}

function shotFrames(
  step: PlayStep,
  previous: PlayStep | undefined,
  moment: PlayMoment,
  ctx: MomentContext,
  ball: Point,
  at: (across: number, up: number) => Point,
  push: (frame: Omit<Frame, 'homeAttacking'>) => void,
): Point {
  const name = ctx.nameOf
  const shooter = name(step.playerId)

  const from =
    step.shot === ShotKind.Penalty
      ? at(50, 89)
      : step.shot === ShotKind.FreeKick
        ? ball
        : step.shot === ShotKind.Header
          ? at(42 + (moment.minute % 17), 92)
          : at(SHOT_ACROSS[moment.lane], 82)

  // A pass that made the chance, unless the ball came in from a cross or a dead ball.
  const deliveredAlready =
    previous?.kind === PlayStepKind.Cross ||
    previous?.kind === PlayStepKind.Corner ||
    previous?.kind === PlayStepKind.FreeKick
  if (step.partnerId && !deliveredAlready) {
    const passer = ctx.spotOf(step.partnerId, ball, moment.teamId === ctx.homeTeamId) ?? ball
    push({
      ms: 450,
      ball: from,
      line: { from: passer, to: from, kind: 'pass' },
      active: [step.partnerId, ...idList(step.playerId)],
      label: `${name(step.partnerId)} → ${shooter}`,
    })
  } else {
    push({ ms: 350, ball: from, active: idList(step.playerId), setPiece: deliveredAlready && previous?.kind !== PlayStepKind.Cross })
  }

  push({
    ms: 400,
    ball: from,
    active: idList(step.playerId),
    label: `${shooter} ${step.shot === ShotKind.Header ? 'başla vurur' : 'vurur'}${xgText(step.xg)}`,
    setPiece: deliveredAlready && previous?.kind !== PlayStepKind.Cross,
  })

  const offset = (moment.minute % 5) - 2
  switch (step.outcome) {
    case ShotOutcome.Goal: {
      const net = at(50 + offset * 2, 101.5)
      push({ ms: 1800, ball: net, line: { from, to: net, kind: 'shot' }, active: idList(step.playerId), label: `QOL! ${shooter}`, goal: true })
      push(KICK_OFF_FRAME)
      return CENTRE
    }
    case ShotOutcome.Saved: {
      const hands = at(50 + offset * 2, 98)
      push({ ms: 700, ball: hands, line: { from, to: hands, kind: 'shot' }, active: idList(step.opponentId), label: `${name(step.opponentId)} xilas etdi` })
      return hands
    }
    case ShotOutcome.Blocked: {
      const towardGoal = to(from, at(50, 100))
      const block = { x: from.x + towardGoal.x * 0.25, y: from.y + towardGoal.y * 0.25 }
      push({ ms: 650, ball: block, line: { from, to: block, kind: 'shot' }, active: idList(step.opponentId), label: `${name(step.opponentId)} blokladı` })
      return block
    }
    default: {
      const wide = at(offset >= 0 ? 62 : 38, 102)
      push({ ms: 650, ball: wide, line: { from, to: wide, kind: 'shot' }, active: idList(step.playerId), label: 'Zərbə yan keçdi' })
      return wide
    }
  }
}

const to = (a: Point, b: Point): Point => ({ x: b.x - a.x, y: b.y - a.y })

const CENTRE: Point = { x: PITCH_LENGTH / 2, y: PITCH_WIDTH / 2 }
const KICK_OFF_FRAME: Omit<Frame, 'homeAttacking'> = { ms: 700, ball: CENTRE, active: [], reset: true }

// ---- Movement -----------------------------------------------------------------
//
// The engine decides who has the ball, where the move goes and how it ends;
// it does not track where each player runs. The movement below is drawn from
// those facts. Each side keeps its shape, squeezed into about half the pitch,
// and the whole block sits higher or deeper with the ball: the side on it
// climbs as the ball goes forward, the other drops towards its own goal and
// narrows, and both slide across to the ball's side. The players in the step
// go to where it happens.

/** Share of the pitch's length a side's shape covers, keeper to striker. */
const SHAPE_SPAN = 0.5
/** Where the back of the shape sits, in per cent from the side's own goal line, deepest and highest. */
const BLOCK_DEEPEST = 2
const BLOCK_HIGHEST = 34
/** The block at kick-off: each side in its own half. */
const BLOCK_KICK_OFF = 6
const NARROW = 0.85
const SLIDE_ATTACKING = 0.15
const SLIDE_DEFENDING = 0.25

/** How high a side's block sits, 0–1, from how far up its pitch the ball is (0–100). */
function blockHeight(ballUp: number, attacking: boolean): number {
  return attacking
    ? Math.min(1, Math.max(0, (ballUp - 30) / 60))
    : Math.min(1, Math.max(0, (ballUp - 10) / 80)) * 0.8
}

/**
 * Where a player is drawn in this picture. `spot` is his place in his
 * side's shape, as his side sees it.
 */
export function positionOf(id: string, spot: Spot, home: boolean, role: PlayerRole, frame: Frame | null): Point {
  const forward = home ? 1 : -1
  const keeper = role === PlayerRole.GK

  if (frame && !frame.reset && frame.active.includes(id)) {
    const attacking = frame.homeAttacking === home
    const line = frame.line
    if (line?.kind === 'pass') return clamp(id === frame.active[0] ? line.from : behind(line.to, forward, BESIDE_BALL))
    if (line?.kind === 'shot' && attacking) return clamp(behind(line.from, forward, BESIDE_BALL))
    // Whoever is in the step stands at the ball: an attacker just behind it,
    // a defender between it and his own goal.
    return clamp(behind(frame.ball, forward, BESIDE_BALL))
  }

  if (frame?.setPiece && !keeper) {
    const place = setPiecePlace(id, role, frame.homeAttacking === home)
    if (place) return clamp(toPitch(place, home))
  }

  // The ball as this side sees it: how far up its pitch, and across from its left.
  const ballUp = frame && !frame.reset ? ((home ? frame.ball.x : PITCH_LENGTH - frame.ball.x) / PITCH_LENGTH) * 100 : 50
  const ballAcross = frame && !frame.reset ? ((home ? frame.ball.y : PITCH_WIDTH - frame.ball.y) / PITCH_WIDTH) * 100 : 50
  const attacking = !!frame && !frame.reset && frame.homeAttacking === home
  const height = frame && !frame.reset ? blockHeight(ballUp, attacking) : null
  const back = height === null ? BLOCK_KICK_OFF : BLOCK_DEEPEST + (BLOCK_HIGHEST - BLOCK_DEEPEST) * height

  let up: number
  let across: number
  if (keeper) {
    up = 3 + 8 * (height ?? 0)
    across = 50 + (ballAcross - 50) * 0.12
  } else {
    up = back + spot.y * SHAPE_SPAN
    const width = attacking || height === null ? 1 : NARROW
    const slide = height === null ? 0 : attacking ? SLIDE_ATTACKING : SLIDE_DEFENDING
    across = 50 + (spot.x - 50) * width + (ballAcross - 50) * slide
  }

  return clamp(toPitch({ x: across, y: up }, home))
}

/** Who goes up for a set piece, and who packs the area against it. */
const UP_FOR_SET_PIECES: ReadonlySet<PlayerRole> = new Set([PlayerRole.CB, PlayerRole.ST, PlayerRole.CAM])
const BACK_FOR_SET_PIECES: ReadonlySet<PlayerRole> = new Set([
  PlayerRole.CB, PlayerRole.LB, PlayerRole.RB, PlayerRole.LWB, PlayerRole.RWB, PlayerRole.CDM, PlayerRole.CM,
])

/**
 * A spot in the box for a set piece, as the player's side sees it, or none
 * for a player who keeps his place. Who stands where in the box is spread by
 * the player's id, so the same man takes the same spot each time.
 */
function setPiecePlace(id: string, role: PlayerRole, attacking: boolean): Spot | null {
  const h = hash(id)
  if (attacking) return UP_FOR_SET_PIECES.has(role) ? { x: 36 + (h % 28), y: 86 + (h % 7) } : null
  return BACK_FOR_SET_PIECES.has(role) ? { x: 32 + (h % 36), y: 4 + (h % 9) } : null
}

function hash(text: string): number {
  let h = 0
  for (let i = 0; i < text.length; i++) h = (h * 31 + text.charCodeAt(i)) >>> 0
  return h
}

/** Metres between the ball and the man playing it, so neither hides the other. */
const BESIDE_BALL = 2.6

/** Closest two shirts may stand before they are eased apart, in metres. */
const SHIRT_GAP = 4

/**
 * Eases apart shirts drawn on top of each other — a winger and the full-back
 * marking him — so both numbers can be read. Players in the step stay put.
 */
export function separate(points: Record<string, Point>, fixed: Set<string>): Record<string, Point> {
  const ids = Object.keys(points)
  const out: Record<string, Point> = {}
  for (const id of ids) out[id] = { ...points[id] }

  for (let pass = 0; pass < 3; pass++) {
    for (let i = 0; i < ids.length; i++) {
      for (let j = i + 1; j < ids.length; j++) {
        const a = out[ids[i]]
        const b = out[ids[j]]
        const dx = b.x - a.x
        const dy = b.y - a.y
        const gap = Math.hypot(dx, dy)
        if (gap >= SHIRT_GAP) continue
        const push = (SHIRT_GAP - gap) / 2
        // Two on the very same spot part across the pitch.
        const ux = gap > 0.01 ? dx / gap : 0
        const uy = gap > 0.01 ? dy / gap : 1
        const aFixed = fixed.has(ids[i])
        const bFixed = fixed.has(ids[j])
        if (aFixed && bFixed) continue
        const share = aFixed || bFixed ? 2 : 1
        if (!aFixed) out[ids[i]] = clamp({ x: a.x - ux * push * share, y: a.y - uy * push * share })
        if (!bFixed) out[ids[j]] = clamp({ x: b.x + ux * push * share, y: b.y + uy * push * share })
      }
    }
  }

  return out
}

/** A point a little behind another, as a side attacking `forward` sees it. */
const behind = (p: Point, forward: number, metres: number): Point => ({ x: p.x - forward * metres, y: p.y })

const clamp = (p: Point): Point => ({
  x: Math.min(PITCH_LENGTH - 1, Math.max(1, p.x)),
  y: Math.min(PITCH_WIDTH - 1, Math.max(1, p.y)),
})

const idList = (id: string | null | undefined): string[] => (id ? [id] : [])
