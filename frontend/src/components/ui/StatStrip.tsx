/**
 * A row of headline figures across the top of a page: what the page is about
 * in four or five numbers, before the detail below it.
 */
export interface StatItem {
  label: string
  value: string
  /** A line under the figure: its context or unit. */
  sub?: string
  tone?: 'win' | 'draw' | 'loss' | 'accent'
}

const TONES = {
  win: 'text-win',
  draw: 'text-draw',
  loss: 'text-loss',
  accent: 'text-title',
} as const

export function StatStrip({ items }: { items: StatItem[] }) {
  return (
    <div className="mb-5 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
      {items.map((item) => (
        <div key={item.label} className="portal-tile px-4 py-3.5">
          <p className="text-[0.66rem] font-bold tracking-[0.12em] text-muted uppercase">{item.label}</p>
          <p className={`font-pitch mt-1.5 text-[1.85rem] leading-none font-bold ${item.tone ? TONES[item.tone] : ''}`}>
            {item.value}
          </p>
          {item.sub && <p className="mt-1 truncate text-[0.7rem] text-muted">{item.sub}</p>}
        </div>
      ))}
    </div>
  )
}
