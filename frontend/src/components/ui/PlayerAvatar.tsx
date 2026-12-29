import { useState } from 'react'

import { Position } from '@/types'

/**
 * A player's face. The data carries no photographs yet, so the small sizes
 * print his initials on a disc in the colour of his line (keeper, defence,
 * midfield, attack) and the large ones frame a plain silhouette with his
 * initials, as a team sheet does for a man without a picture. Pass
 * `photoUrl` once photographs exist and every size shows it instead, falling
 * back to the drawing if the image fails.
 */
const TONES: Record<Position, { disc: string; fill: string; edge: string }> = {
  [Position.GK]: { disc: 'bg-pos-gk/15 text-pos-gk ring-pos-gk/40', fill: 'text-pos-gk', edge: 'border-pos-gk' },
  [Position.DEF]: { disc: 'bg-pos-def/15 text-pos-def ring-pos-def/40', fill: 'text-pos-def', edge: 'border-pos-def' },
  [Position.MID]: { disc: 'bg-pos-mid/15 text-pos-mid ring-pos-mid/40', fill: 'text-pos-mid', edge: 'border-pos-mid' },
  [Position.FWD]: { disc: 'bg-pos-fwd/15 text-pos-fwd ring-pos-fwd/40', fill: 'text-pos-fwd', edge: 'border-pos-fwd' },
}

const NEUTRAL = { disc: 'bg-raised text-muted ring-line', fill: 'text-muted', edge: 'border-line' }

const SIZES = {
  xs: 'size-6 text-[0.6rem]',
  sm: 'size-8 text-[0.7rem]',
  md: 'size-10 text-xs',
  lg: 'size-16 text-sm',
  xl: 'size-28 text-lg',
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
  photoUrl,
  label,
  className = '',
}: {
  name: string
  position?: Position | null
  size?: keyof typeof SIZES
  /** A photograph, when the data has one. */
  photoUrl?: string | null
  /** What to write in place of the initials, such as the player's role. */
  label?: string
  className?: string
}) {
  const [failed, setFailed] = useState(false)
  const text = label ?? initials(name)
  const tone = position === undefined || position === null ? NEUTRAL : TONES[position]
  const portrait = size === 'lg' || size === 'xl'

  if (photoUrl && !failed) {
    return (
      <img
        src={photoUrl}
        alt=""
        loading="lazy"
        onError={() => setFailed(true)}
        className={`shrink-0 object-cover ${portrait ? `rounded-[6px] border-b-2 ${tone.edge}` : 'rounded-full'} ${SIZES[size]} ${className}`}
      />
    )
  }

  if (portrait) {
    return (
      <span
        aria-hidden
        className={`relative inline-block shrink-0 overflow-hidden rounded-[6px] border-b-2 bg-raised select-none ${tone.edge} ${SIZES[size]} ${className}`}
      >
        <Silhouette className={`absolute inset-x-0 bottom-0 h-[88%] w-full opacity-25 ${tone.fill}`} />
        <span className={`absolute top-1.5 left-2 font-pitch font-black tracking-[0.04em] ${tone.fill}`}>
          {text}
        </span>
      </span>
    )
  }

  return (
    <span
      aria-hidden
      className={`inline-grid shrink-0 place-items-center rounded-full font-semibold tracking-wide ring-1 ring-inset select-none ${SIZES[size]} ${tone.disc} ${className}`}
    >
      {text}
    </span>
  )
}

/** A plain head and shoulders, the outline a kit supplier leaves for a photo. */
function Silhouette({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 100 100" preserveAspectRatio="xMidYMax meet" className={className} fill="currentColor">
      <circle cx="50" cy="36" r="19" />
      <path d="M14 100c0-21 15-35 36-35s36 14 36 35z" />
    </svg>
  )
}
