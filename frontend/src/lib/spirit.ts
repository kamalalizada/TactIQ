/**
 * How form and morale read to the manager. The thresholds mirror
 * `Simulation/PlayerSpirit.cs`: a computer manager drops a starter below
 * 5.9 for a deputy at 7.0 or above, and 65 is a content player.
 */

export const NEUTRAL_FORM = 6.5
export const NEUTRAL_MORALE = 65

export type Tone = 'win' | 'draw' | 'loss' | 'muted'

export function formLabel(form: number): string {
  if (form >= 7.0) return 'Formda'
  if (form < 5.9) return 'Formdan düşüb'
  return 'Normal'
}

export function formTone(form: number): Tone {
  if (form >= 7.0) return 'win'
  if (form < 5.9) return 'loss'
  return 'muted'
}

export function moraleLabel(morale: number): string {
  if (morale < 35) return 'Çox pis'
  if (morale < 50) return 'Pis'
  if (morale < 70) return 'Normal'
  if (morale < 85) return 'Yaxşı'
  return 'Əla'
}

export function moraleTone(morale: number): Tone {
  if (morale < 50) return 'loss'
  if (morale < 70) return 'muted'
  return 'win'
}

/** Tailwind text colour for a tone. */
export const TONE_TEXT: Record<Tone, string> = {
  win: 'text-win',
  draw: 'text-draw',
  loss: 'text-loss',
  muted: 'text-muted',
}
