/**
 * The sounds of a decisive moment, made in the browser with Web Audio: no
 * files to load and nothing anyone else owns. A low crowd murmur while the
 * manager lines it up, the thump of the strike, a roar for a goal and a groan
 * for a miss or a save. Everything is quiet by design; the save's setting
 * turns it off altogether.
 */
export interface MomentSound {
  crowd(): void
  kick(): void
  roar(): void
  groan(): void
  stop(): void
}

const SILENT: MomentSound = {
  crowd: () => {},
  kick: () => {},
  roar: () => {},
  groan: () => {},
  stop: () => {},
}

let shared: AudioContext | null = null

function context(): AudioContext | null {
  if (typeof window === 'undefined') return null
  const Ctor =
    window.AudioContext ??
    (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext
  if (!Ctor) return null
  shared ??= new Ctor()
  if (shared.state === 'suspended') shared.resume().catch(() => {})
  return shared
}

/** Two seconds of pink-ish noise, the stuff a crowd is made of. */
function noiseBuffer(ctx: AudioContext): AudioBuffer {
  const length = ctx.sampleRate * 2
  const buffer = ctx.createBuffer(1, length, ctx.sampleRate)
  const data = buffer.getChannelData(0)
  let last = 0
  for (let i = 0; i < length; i++) {
    const white = Math.random() * 2 - 1
    last = (last + 0.02 * white) / 1.02
    data[i] = last * 3.5
  }
  return buffer
}

export function momentSound(enabled: boolean): MomentSound {
  if (!enabled) return SILENT
  const ctx = context()
  if (!ctx) return SILENT

  const buffer = noiseBuffer(ctx)
  let murmur: { source: AudioBufferSourceNode; gain: GainNode } | null = null

  /** A burst of crowd noise shaped by a band and an envelope. */
  const swell = (peak: number, attack: number, hold: number, release: number, frequency: number) => {
    const now = ctx.currentTime
    const source = ctx.createBufferSource()
    source.buffer = buffer
    source.loop = true
    const band = ctx.createBiquadFilter()
    band.type = 'bandpass'
    band.frequency.value = frequency
    band.Q.value = 0.7
    const gain = ctx.createGain()
    gain.gain.setValueAtTime(0.0001, now)
    gain.gain.exponentialRampToValueAtTime(peak, now + attack)
    gain.gain.setValueAtTime(peak, now + attack + hold)
    gain.gain.exponentialRampToValueAtTime(0.0001, now + attack + hold + release)
    source.connect(band).connect(gain).connect(ctx.destination)
    source.start(now)
    source.stop(now + attack + hold + release + 0.05)
  }

  return {
    crowd() {
      if (murmur) return
      const source = ctx.createBufferSource()
      source.buffer = buffer
      source.loop = true
      const low = ctx.createBiquadFilter()
      low.type = 'lowpass'
      low.frequency.value = 900
      const gain = ctx.createGain()
      gain.gain.setValueAtTime(0.0001, ctx.currentTime)
      gain.gain.exponentialRampToValueAtTime(0.05, ctx.currentTime + 0.8)
      source.connect(low).connect(gain).connect(ctx.destination)
      source.start()
      murmur = { source, gain }
    },
    kick() {
      const now = ctx.currentTime
      const osc = ctx.createOscillator()
      osc.type = 'sine'
      osc.frequency.setValueAtTime(140, now)
      osc.frequency.exponentialRampToValueAtTime(45, now + 0.12)
      const gain = ctx.createGain()
      gain.gain.setValueAtTime(0.5, now)
      gain.gain.exponentialRampToValueAtTime(0.001, now + 0.18)
      osc.connect(gain).connect(ctx.destination)
      osc.start(now)
      osc.stop(now + 0.2)
    },
    roar() {
      swell(0.35, 0.15, 1.2, 1.4, 1100)
    },
    groan() {
      swell(0.16, 0.12, 0.4, 0.9, 420)
    },
    stop() {
      if (!murmur) return
      const { source, gain } = murmur
      murmur = null
      gain.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + 0.6)
      source.stop(ctx.currentTime + 0.65)
    },
  }
}
