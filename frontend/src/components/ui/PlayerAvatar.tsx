import { Position } from '@/types'

/**
 * A player's face where the game has no photograph: his initials on a disc in
 * the colour of his line, so a list reads keeper, defence, midfield, attack at
 * a glance. Never an image, the data carries none.
 */
const TONES: Record<Position, string> = {
  [Position.GK]: 'bg-pos-gk/15 text-pos-gk ring-pos-gk/40',
  [Position.DEF]: 'bg-pos-def/15 text-pos-def ring-pos-def/40',
  [Position.MID]: 'bg-pos-mid/15 text-pos-mid ring-pos-mid/40',
  [Position.FWD]: 'bg-pos-fwd/15 text-pos-fwd ring-pos-fwd/40',
}

const SIZES = {
  xs: 'size-6 text-[0.6rem]',
  sm: 'size-8 text-[0.7rem]',
  md: 'size-10 text-xs',
  lg: 'size-14 text-base',
} as const

export function initials(name: string): string {
  const words = name.trim().split(/\s+/).filter(Boolean)
  if (words.length === 0) return '?'
  if (words.length === 1) return words[0].slice(0, 2).toUpperCase()
  return (words[0][0] + words[words.length - 1][0]).toUpperCase()
}

export function PlayerAvatar({
  name,
  position,
  size = 'sm',
  className = '',
}: {
  name: string
  position?: Position | null
  size?: keyof typeof SIZES
  className?: string
}) {
  const tone =
    position === undefined || position === null ? 'bg-raised text-muted ring-line' : TONES[position]
  return (
    <span
      aria-hidden
      className={`inline-grid shrink-0 place-items-center rounded-full font-semibold tracking-wide ring-1 ring-inset select-none ${SIZES[size]} ${tone} ${className}`}
    >
      {initials(name)}
    </span>
  )
}
