import { INSTRUCTIONS, type InstructionLevel, type TeamInstructions } from '@/types'

/**
 * The five team instructions, each a choice of three. Used before a match on
 * the squad page, where it sets the club's standing orders, and in a live
 * match, where it changes them for the rest of the game.
 */
export function InstructionsPanel({
  value,
  onChange,
  disabled = false,
  compact = false,
}: {
  value: TeamInstructions
  onChange: (next: TeamInstructions) => void
  disabled?: boolean
  /** Hides the explanations, for the narrow live panel. */
  compact?: boolean
}) {
  return (
    <div className="space-y-3">
      {INSTRUCTIONS.map((instruction) => (
        <div key={instruction.key}>
          <span className="mb-1 block text-xs text-muted" title={instruction.hint}>
            {instruction.label}
          </span>
          <div className="grid grid-cols-3 gap-1.5">
            {instruction.levels.map((label, index) => {
              const level = index as InstructionLevel
              const active = value[instruction.key] === level
              return (
                <button
                  key={label}
                  type="button"
                  disabled={disabled}
                  aria-pressed={active}
                  onClick={() => !active && onChange({ ...value, [instruction.key]: level })}
                  className={`rounded border px-2 py-1.5 text-xs font-medium transition-colors disabled:opacity-40 ${
                    active ? 'border-accent bg-chalk text-[#0a0e13]' : 'border-line bg-bg text-muted hover:text-ink'
                  }`}
                >
                  {label}
                </button>
              )
            })}
          </div>
          {!compact && <p className="mt-1 text-[0.7rem] text-muted">{instruction.hint}</p>}
        </div>
      ))}
    </div>
  )
}
