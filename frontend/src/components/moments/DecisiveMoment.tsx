import {
  useCallback,
  useEffect,
  useLayoutEffect,
  useRef,
  useState,
  type PointerEvent,
  type RefObject,
} from 'react'
import { createPortal } from 'react-dom'

import { momentSound, type MomentSound } from '@/lib/momentSound'
import {
  DiveZone,
  LiveMatchStatus,
  MomentKind,
  ShotOutcome,
  type LiveState,
  type MomentAnswerRequest,
  type MomentResult,
  type MomentView,
} from '@/types'

/**
 * "Həlledici an" (docs/decisions.md, Q33): the match stops at a big chance or
 * a penalty and the screen becomes the goal, seen from behind the man taking
 * it. On his own side's strikes the manager clicks where to put it and stops
 * the power bar; on the other side's penalties he picks where his keeper
 * dives. The server decides what comes of it; this page only asks and then
 * plays back what the server says happened.
 */

type Phase = 'intro' | 'aim' | 'power' | 'dive' | 'sent' | 'result'
type Pose = 'ready' | 'dive-high' | 'dive-low' | 'catch' | 'beaten'

const KEEPERS = ['a', 'b', 'c'] as const

/** Each pose's size in its file, per keeper, so all are drawn at one scale. */
const POSE_SIZE: Record<(typeof KEEPERS)[number], Record<Pose, [number, number]>> = {
  a: { ready: [156, 204], 'dive-high': [268, 184], 'dive-low': [252, 100], catch: [128, 200], beaten: [244, 84] },
  b: { ready: [164, 204], 'dive-high': [284, 192], 'dive-low': [248, 96], catch: [132, 204], beaten: [248, 88] },
  c: { ready: [176, 204], 'dive-high': [280, 192], 'dive-low': [252, 100], catch: [140, 200], beaten: [252, 80] },
}
const STANDING_HEIGHT = 204
const SHOOTER_SIZE: [number, number] = [228, 232]

/** A keeper stands at about four fifths of the bar's height. */
const KEEPER_TO_BAR = 0.78
const INTRO_MS = 1000
const FLIGHT_MS = 650
const RESULT_CLOSE_MS = 3000
/** One sweep of the power bar, empty to full. */
const POWER_SWEEP_MS = 700

const isStrike = (kind: MomentKind) =>
  kind === MomentKind.Shot || kind === MomentKind.Penalty || kind === MomentKind.ShootoutKick

const isShootout = (kind: MomentKind) =>
  kind === MomentKind.ShootoutKick || kind === MomentKind.ShootoutSave

function headline(moment: MomentView): string {
  switch (moment.kind) {
    case MomentKind.Shot:
      return `${moment.shooterName} zərbəyə hazırlaşır!`
    case MomentKind.Penalty:
      return `Penalti! Topun qarşısında ${moment.shooterName}.`
    case MomentKind.PenaltyAgainst:
      return `Rəqibə penalti! ${moment.shooterName} vurur.`
    case MomentKind.ShootoutKick:
      return `Penalti seriyası: ${moment.shooterName} vurur.`
    default:
      return `Penalti seriyası: rəqibdən ${moment.shooterName} vurur.`
  }
}

function instruction(phase: Phase, kind: MomentKind): string {
  if (phase === 'aim') return 'Qapıda topu göndərmək istədiyiniz yerə toxunun.'
  if (phase === 'power') return 'Zolaq yaşıl hissədə olanda toxunun (və ya Boşluq düyməsi).'
  if (phase === 'dive') return 'Qapıçınız hara atılsın?'
  if (phase === 'sent') return isStrike(kind) ? 'Zərbə…' : 'Qapıçı atılır…'
  return ''
}

function verdict(result: MomentResult): { text: string; good: boolean } {
  const striking = isStrike(result.kind)
  if (striking) {
    if (result.outcome === ShotOutcome.Goal) return { text: 'QOL!', good: true }
    if (result.outcome === ShotOutcome.Saved) return { text: 'Qapıçı tutdu', good: false }
    return { text: 'Qapıdan kənar', good: false }
  }
  if (result.outcome === ShotOutcome.Goal) return { text: 'Qol buraxıldı', good: false }
  if (result.outcome === ShotOutcome.Saved) return { text: 'XİLAS ETDİNİZ!', good: true }
  return { text: 'Rəqib qaçırdı!', good: true }
}

/** The same keeper for the whole of one moment, one of the three otherwise at random. */
function keeperFor(id: string): (typeof KEEPERS)[number] {
  let hash = 0
  for (let i = 0; i < id.length; i++) hash = (hash * 31 + id.charCodeAt(i)) | 0
  return KEEPERS[Math.abs(hash) % KEEPERS.length]
}

const isLeft = (zone: DiveZone) => zone === DiveZone.TopLeft || zone === DiveZone.BottomLeft
const isHigh = (zone: DiveZone) => zone === DiveZone.TopLeft || zone === DiveZone.TopRight

/** Triangle wave, 0 → 1 → 0, for the power bar. */
function sweep(ms: number): number {
  const t = (ms / POWER_SWEEP_MS) % 2
  return t <= 1 ? t : 2 - t
}

export function DecisiveMoment({
  state,
  sounds,
  onAnswer,
  onPause,
}: {
  state: LiveState
  sounds: boolean
  onAnswer: (answer: MomentAnswerRequest) => void
  onPause: (paused: boolean) => void
}) {
  const [moment, setMoment] = useState<MomentView | null>(null)
  const [phase, setPhase] = useState<Phase>('intro')
  const [aim, setAim] = useState<{ x: number; y: number } | null>(null)
  const [result, setResult] = useState<MomentResult | null>(null)
  const [step, setStep] = useState(0)
  const [size, setSize] = useState({ w: 800, h: 500 })

  const scene = useRef<HTMLDivElement>(null)
  const powerFill = useRef<HTMLDivElement>(null)
  const powerValue = useRef(0)
  const sound = useRef<MomentSound | null>(null)
  const timers = useRef<number[]>([])

  const paused = state.status === LiveMatchStatus.Paused

  const later = useCallback((ms: number, fn: () => void) => {
    timers.current.push(window.setTimeout(fn, ms))
  }, [])

  const clearTimers = () => {
    timers.current.forEach((t) => window.clearTimeout(t))
    timers.current = []
  }

  // A new moment: the intro card, then his turn.
  const incoming = state.moment ?? null
  useEffect(() => {
    if (!incoming || incoming.id === moment?.id) return
    clearTimers()
    setMoment(incoming)
    setResult(null)
    setAim(null)
    setStep(0)
    setPhase('intro')
    sound.current ??= momentSound(sounds)
    sound.current.crowd()
    later(INTRO_MS, () => setPhase(isStrike(incoming.kind) ? 'aim' : 'dive'))
  }, [incoming, moment?.id, sounds, later])

  // Its outcome, once the server has it: play it back, then close.
  const settled = state.lastMoment ?? null
  useEffect(() => {
    if (!moment || !settled || settled.id !== moment.id || result) return
    clearTimers()
    setResult(settled)
    setPhase('result')
    setStep(0)

    const s = sound.current
    s?.kick()
    later(30, () => setStep(1)) // the ball leaves the foot
    later(120, () => setStep(2)) // the keeper goes
    later(FLIGHT_MS, () => {
      setStep(3) // it arrives
      const good = verdict(settled).good
      if (good) s?.roar()
      else s?.groan()
    })
    later(FLIGHT_MS + 450, () => setStep(4)) // a beaten keeper lands
    later(RESULT_CLOSE_MS, () => {
      s?.stop()
      setMoment(null)
      setResult(null)
    })
  }, [settled, moment, result, later])

  // The match moved on without a result for it (skipped to the end): close.
  useEffect(() => {
    if (
      moment &&
      !incoming &&
      !result &&
      settled?.id !== moment.id &&
      state.status === LiveMatchStatus.Finished
    ) {
      sound.current?.stop()
      setMoment(null)
    }
  }, [moment, incoming, result, settled?.id, state.status])

  useEffect(
    () => () => {
      clearTimers()
      sound.current?.stop()
    },
    [],
  )

  // The scene is drawn in pixels from its own size, so the goal keeps its shape.
  useLayoutEffect(() => {
    const el = scene.current
    if (!el) return
    const observer = new ResizeObserver(([entry]) => {
      const { width, height } = entry.contentRect
      setSize({ w: width, h: height })
    })
    observer.observe(el)
    return () => observer.disconnect()
  }, [moment])

  // The power bar runs while he has it.
  useEffect(() => {
    if (phase !== 'power' || paused) return
    let frame = 0
    const started = performance.now()
    const run = (now: number) => {
      const value = sweep(now - started)
      powerValue.current = value
      if (powerFill.current) powerFill.current.style.width = `${value * 100}%`
      frame = requestAnimationFrame(run)
    }
    frame = requestAnimationFrame(run)
    return () => cancelAnimationFrame(frame)
  }, [phase, paused])

  const strike = useCallback(() => {
    if (phase !== 'power' || !aim || paused) return
    setPhase('sent')
    onAnswer({ aimX: aim.x, aimY: aim.y, power: powerValue.current })
  }, [phase, aim, paused, onAnswer])

  useEffect(() => {
    if (phase !== 'power') return
    const onKey = (e: KeyboardEvent) => {
      if (e.code === 'Space') {
        e.preventDefault()
        strike()
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [phase, strike])

  // ---- countdown, from the server's figure, run down locally ----
  const [left, setLeft] = useState<number | null>(null)
  const serverLeft = state.momentSecondsLeft ?? null
  useEffect(() => {
    if (serverLeft == null) {
      setLeft(null)
      return
    }
    setLeft(serverLeft)
    if (paused) return
    const started = performance.now()
    const id = window.setInterval(() => {
      setLeft(Math.max(0, serverLeft - (performance.now() - started) / 1000))
    }, 100)
    return () => window.clearInterval(id)
  }, [serverLeft, paused, state.moment?.id])

  if (!moment) return null

  // ---- geometry: a goal three times as wide as it is high ----
  const { w, h } = size
  const gw = Math.min(w * 0.72, h * 1.7)
  const gh = gw / 3
  const gx = (w - gw) / 2
  const gy = h * 0.2
  const groundY = gy + gh
  const px = (x: number) => gx + ((x + 1) / 2) * gw
  const py = (y: number) => gy + (1 - y) * gh
  const scale = (gh * KEEPER_TO_BAR) / STANDING_HEIGHT

  const keeper = keeperFor(moment.id)
  const dive = result?.keeperDive ?? DiveZone.Middle
  const pose: Pose =
    !result || step < 2
      ? 'ready'
      : dive === DiveZone.Middle
        ? result.outcome === ShotOutcome.Saved
          ? 'catch'
          : 'ready'
        : step >= 4 && result.outcome === ShotOutcome.Goal
          ? 'beaten'
          : isHigh(dive)
            ? 'dive-high'
            : 'dive-low'

  const [natW, natH] = POSE_SIZE[keeper][pose]
  const kw = natW * scale
  const kh = natH * scale
  const mirrored = pose !== 'ready' && pose !== 'catch' && !isLeft(dive)
  const side = isLeft(dive) ? -1 : 1
  const keeperCentre =
    pose === 'ready' || pose === 'catch' ? 0 : pose === 'beaten' ? side * 0.4 : side * 0.55
  const keeperBottom = pose === 'dive-high' ? 0.25 : pose === 'dive-low' ? 0.02 : 0
  const keeperLeft = px(keeperCentre) - kw / 2
  const keeperTop = py(keeperBottom) - kh

  // The ball, from the spot to where it went.
  const spotX = w / 2
  const spotY = h * 0.88
  const ballSize = Math.max(14, gw * 0.045)
  const flying = result != null && step >= 1
  const ballX = flying ? px(result.ballX) : spotX
  const ballY = flying ? py(result.ballY) : spotY
  const ballScale = flying ? 0.5 : 1

  const shooterH = h * 0.5
  const shooterW = (SHOOTER_SIZE[0] / SHOOTER_SIZE[1]) * shooterH

  const outcome = result ? verdict(result) : null
  const goalShake = result?.outcome === ShotOutcome.Goal && step >= 3

  const onSceneClick = (e: PointerEvent<HTMLDivElement>) => {
    if (phase !== 'aim' || paused || !scene.current) return
    const rect = scene.current.getBoundingClientRect()
    const x = ((e.clientX - rect.left - gx) / gw) * 2 - 1
    const y = 1 - (e.clientY - rect.top - gy) / gh
    if (x < -1.4 || x > 1.4 || y < -0.15 || y > 1.4) return
    setAim({ x: Math.max(-1.3, Math.min(1.3, x)), y: Math.max(0, Math.min(1.3, y)) })
    setPhase('power')
  }

  const pickDive = (zone: DiveZone) => {
    if (phase !== 'dive' || paused) return
    setPhase('sent')
    onAnswer({ dive: zone })
  }

  const secondsShown = left == null ? null : Math.ceil(left)
  const shootout = state.shootout

  // Drawn in the body: the page fades in with a transform, which would
  // otherwise pin this fixed layer to the page rather than the screen.
  return createPortal(
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/85 p-2 backdrop-blur-sm sm:p-6"
      role="dialog"
      aria-modal="true"
      aria-label="Həlledici an"
    >
      <div className="relative w-full max-w-[920px] overflow-hidden rounded-xl border border-white/10 shadow-2xl">
        {/* ---- the scene ---- */}
        <div
          ref={scene}
          className={`relative aspect-[16/11] w-full touch-none select-none overflow-hidden ${
            phase === 'aim' ? 'cursor-crosshair' : phase === 'power' ? 'cursor-pointer' : ''
          } ${goalShake ? 'animate-[moment-shake_0.35s_ease-in-out_2]' : ''}`}
          style={{
            background: `linear-gradient(to bottom, #0b1020 0%, #131b33 ${((groundY - gh * 0.15) / h) * 100}%, #1f6b35 ${((groundY - gh * 0.15) / h) * 100}%, #1a5c2e 100%)`,
          }}
          onPointerDown={phase === 'aim' ? onSceneClick : phase === 'power' ? strike : undefined}
        >
          {/* the stands: a crowd of faint dots under the lights */}
          <div
            className="pointer-events-none absolute inset-x-0 top-0 opacity-40"
            style={{
              height: groundY - gh * 0.15,
              backgroundImage:
                'radial-gradient(circle, rgba(255,255,255,0.35) 1px, transparent 1.6px), radial-gradient(circle, rgba(255,214,150,0.25) 1px, transparent 1.6px)',
              backgroundSize: '9px 9px, 13px 13px',
              backgroundPosition: '0 0, 4px 6px',
              maskImage: 'linear-gradient(to bottom, transparent, black 30%, black 85%, transparent)',
            }}
          />
          <div
            className="pointer-events-none absolute -top-1/3 left-1/2 h-2/3 w-2/3 -translate-x-1/2 rounded-full opacity-30 blur-3xl"
            style={{ background: 'radial-gradient(circle, #d8e6ff, transparent 70%)' }}
          />

          {/* mown stripes on the grass */}
          <div
            className="pointer-events-none absolute inset-x-0 bottom-0"
            style={{
              top: groundY - gh * 0.15,
              backgroundImage:
                'repeating-linear-gradient(to bottom, rgba(255,255,255,0.05) 0 28px, transparent 28px 56px)',
            }}
          />
          {/* the six-yard line and the spot */}
          <div
            className="pointer-events-none absolute border-2 border-b-0 border-white/40"
            style={{ left: gx - gw * 0.18, width: gw * 1.36, top: groundY, height: h * 0.16 }}
          />
          <div
            className="pointer-events-none absolute rounded-full bg-white/70"
            style={{ left: spotX - 4, top: spotY + ballSize / 2 - 3, width: 8, height: 5 }}
          />

          {/* the net, then the frame */}
          <div
            className="pointer-events-none absolute"
            style={{
              left: gx,
              top: gy,
              width: gw,
              height: gh,
              backgroundColor: 'rgba(255,255,255,0.04)',
              backgroundImage:
                'repeating-linear-gradient(45deg, rgba(255,255,255,0.22) 0 1px, transparent 1px 12px), repeating-linear-gradient(-45deg, rgba(255,255,255,0.22) 0 1px, transparent 1px 12px)',
              transform: goalShake ? 'scale(1.015, 1.03)' : 'none',
              transition: 'transform 120ms ease-out',
            }}
          />
          <div
            className="pointer-events-none absolute border-white"
            style={{
              left: gx - 4,
              top: gy - 4,
              width: gw + 8,
              height: gh + 4,
              borderWidth: '6px 6px 0 6px',
              borderStyle: 'solid',
              boxShadow: '0 0 18px rgba(255,255,255,0.15)',
            }}
          />

          {/* the keeper */}
          <img
            src={`/moments/keeper-${keeper}-${pose}.png`}
            alt=""
            draggable={false}
            className="pointer-events-none absolute"
            style={{
              left: keeperLeft,
              top: keeperTop,
              width: kw,
              height: kh,
              transform: `${mirrored ? 'scaleX(-1)' : ''}`,
              transition:
                step >= 2
                  ? `left ${FLIGHT_MS - 150}ms cubic-bezier(.2,.7,.3,1), top ${FLIGHT_MS - 150}ms cubic-bezier(.2,.7,.3,1)`
                  : 'none',
              filter: 'drop-shadow(0 6px 6px rgba(0,0,0,0.45))',
            }}
          />

          {/* where he aimed */}
          {aim && phase !== 'result' && (
            <div
              className="pointer-events-none absolute rounded-full border-2 border-accent"
              style={{
                left: px(aim.x) - 14,
                top: py(aim.y) - 14,
                width: 28,
                height: 28,
                boxShadow: '0 0 12px rgba(0,229,160,0.8)',
              }}
            />
          )}

          {/* the dive zones, for a kick against him */}
          {phase === 'dive' && !paused && (
            <DiveButtons gx={gx} gy={gy} gw={gw} gh={gh} onPick={pickDive} />
          )}

          {/* the ball */}
          <div
            className="pointer-events-none absolute rounded-full"
            style={{
              left: ballX - ballSize / 2,
              top: ballY - ballSize / 2,
              width: ballSize,
              height: ballSize,
              transform: `scale(${ballScale}) rotate(${flying ? 540 : 0}deg)`,
              transition: flying
                ? `left ${FLIGHT_MS}ms cubic-bezier(.15,.6,.35,1), top ${FLIGHT_MS}ms cubic-bezier(.3,0,.5,1), transform ${FLIGHT_MS}ms linear`
                : 'none',
              background:
                'radial-gradient(circle at 35% 30%, #fff 0 35%, #d7dde4 60%, #9aa4ae 100%)',
              boxShadow: 'inset -2px -3px 4px rgba(0,0,0,0.25), 0 4px 6px rgba(0,0,0,0.4)',
              zIndex: 3,
            }}
          >
            <div
              className="absolute inset-[30%] rounded-full bg-[#1c232b]"
              style={{ clipPath: 'polygon(50% 0, 100% 38%, 82% 100%, 18% 100%, 0 38%)' }}
            />
          </div>

          {/* the taker, seen from behind */}
          <img
            src="/moments/shooter-kick.png"
            alt=""
            draggable={false}
            className="pointer-events-none absolute"
            style={{
              left: spotX - shooterW * 0.95,
              top: h - shooterH * 0.92,
              width: shooterW,
              height: shooterH,
              zIndex: 2,
              transform: flying ? 'translate(8px, -4px) rotate(-2deg)' : 'none',
              transition: 'transform 180ms ease-out',
              filter: 'drop-shadow(0 8px 10px rgba(0,0,0,0.5))',
            }}
          />
          <div
            className="pointer-events-none absolute rounded-md bg-black/60 px-2 py-0.5 text-xs font-semibold text-white"
            style={{ left: spotX - shooterW * 0.95, top: h - shooterH * 0.92 - 22, zIndex: 2 }}
          >
            #{moment.shooterNumber} {moment.shooterName}
          </div>

          {/* the intro card */}
          {phase === 'intro' && (
            <div className="absolute inset-0 z-10 flex flex-col items-center justify-center bg-black/55 text-center animate-rise">
              <p className="font-pitch text-3xl font-black tracking-wide text-accent sm:text-5xl">
                Həlledici an!
              </p>
              <p className="mt-2 px-4 text-sm text-white/90 sm:text-base">{headline(moment)}</p>
            </div>
          )}

          {/* how it came out */}
          {outcome && step >= 3 && (
            <div className="pointer-events-none absolute inset-x-0 top-[6%] z-10 text-center animate-rise">
              <p
                className={`font-pitch text-4xl font-black drop-shadow-lg sm:text-6xl ${
                  outcome.good ? 'text-accent' : 'text-loss'
                }`}
              >
                {outcome.text}
              </p>
              {!result?.answered && (
                <p className="mt-1 text-xs text-white/70">Vaxt bitdi, zərbəni oyun özü oynadı.</p>
              )}
            </div>
          )}

          {paused && phase !== 'result' && (
            <div className="absolute inset-0 z-20 flex flex-col items-center justify-center gap-3 bg-black/70">
              <p className="font-pitch text-2xl font-black text-white">Fasilə</p>
              <p className="text-xs text-white/70">Vaxt dayanıb. Hazır olanda davam edin.</p>
              <button type="button" className="btn-primary" onClick={() => onPause(false)}>
                Davam et
              </button>
            </div>
          )}
        </div>

        {/* ---- the bar under the scene: what to do, the clock, pause ---- */}
        <div className="flex flex-wrap items-center gap-3 bg-[#0b1218] px-4 py-3">
          <div className="min-w-0 flex-1">
            <p className="text-[0.65rem] font-semibold tracking-[0.14em] text-accent uppercase">
              Həlledici an{isShootout(moment.kind) && shootout ? ` · seriya ${shootout.homeScore}–${shootout.awayScore}` : ''}
            </p>
            <p className="truncate text-sm text-white/90">
              {phase === 'result' ? headline(moment) : instruction(phase, moment.kind) || headline(moment)}
            </p>
          </div>

          {phase === 'power' && (
            <PowerBar fill={powerFill} target={moment.powerTarget} zone={moment.powerZone} />
          )}

          {secondsShown != null && phase !== 'result' && (
            <div
              className={`flex h-10 w-10 shrink-0 items-center justify-center rounded-full border-2 font-pitch text-lg font-black ${
                secondsShown <= 3 ? 'border-loss text-loss' : 'border-accent text-white'
              }`}
              aria-label={`${secondsShown} saniyə qalıb`}
            >
              {secondsShown}
            </div>
          )}

          {phase !== 'result' && (
            <button
              type="button"
              className="rounded-md border border-white/20 px-3 py-1.5 text-xs font-semibold text-white hover:border-accent"
              onClick={() => onPause(!paused)}
            >
              {paused ? 'Davam et' : 'Fasilə'}
            </button>
          )}
        </div>
      </div>
    </div>,
    document.body,
  )
}

function PowerBar({
  fill,
  target,
  zone,
}: {
  fill: RefObject<HTMLDivElement | null>
  target: number
  zone: number
}) {
  return (
    <div className="relative h-4 w-full overflow-hidden rounded-full bg-white/10 sm:w-64" aria-label="Güc zolağı">
      <div
        className="absolute inset-y-0 bg-accent/35"
        style={{ left: `${(target - zone) * 100}%`, width: `${zone * 2 * 100}%` }}
      />
      <div
        className="absolute inset-y-0 bg-loss/25"
        style={{ left: `${(target + zone) * 100}%`, right: 0 }}
      />
      <div ref={fill} className="absolute inset-y-0 left-0 bg-gradient-to-r from-white/60 to-white" style={{ width: 0 }} />
      <div className="absolute inset-y-0 w-0.5 bg-accent" style={{ left: `${target * 100}%` }} />
    </div>
  )
}

const DIVE_LABELS: Record<DiveZone, string> = {
  [DiveZone.TopLeft]: 'Sol üst',
  [DiveZone.BottomLeft]: 'Sol alt',
  [DiveZone.Middle]: 'Orta',
  [DiveZone.TopRight]: 'Sağ üst',
  [DiveZone.BottomRight]: 'Sağ alt',
}

function DiveButtons({
  gx,
  gy,
  gw,
  gh,
  onPick,
}: {
  gx: number
  gy: number
  gw: number
  gh: number
  onPick: (zone: DiveZone) => void
}) {
  const third = gw / 3
  const cells: { zone: DiveZone; left: number; top: number; width: number; height: number }[] = [
    { zone: DiveZone.TopLeft, left: gx, top: gy, width: third, height: gh / 2 },
    { zone: DiveZone.BottomLeft, left: gx, top: gy + gh / 2, width: third, height: gh / 2 },
    { zone: DiveZone.Middle, left: gx + third, top: gy, width: third, height: gh },
    { zone: DiveZone.TopRight, left: gx + 2 * third, top: gy, width: third, height: gh / 2 },
    { zone: DiveZone.BottomRight, left: gx + 2 * third, top: gy + gh / 2, width: third, height: gh / 2 },
  ]

  return (
    <>
      {cells.map((cell) => (
        <button
          key={cell.zone}
          type="button"
          className="absolute z-[4] flex items-center justify-center border border-white/25 bg-white/5 text-xs font-semibold text-white/90 transition hover:bg-accent/30"
          style={{ left: cell.left, top: cell.top, width: cell.width, height: cell.height }}
          onClick={() => onPick(cell.zone)}
        >
          {DIVE_LABELS[cell.zone]}
        </button>
      ))}
    </>
  )
}
