import { InstructionLevel } from '@/types'

const LEVELS: { level: InstructionLevel; label: string; hint: string }[] = [
  {
    level: InstructionLevel.Low,
    label: 'Yüngül',
    hint: 'Oyunçular hər həftə +4 kondisiya ilə matça çıxır. Mövsümün yarıdan çoxu belə keçsə, 30 yaşdan yuxarılar yayda daha yavaş zəifləyir, gənclər isə əlavə inkişaf etmir.',
  },
  {
    level: InstructionLevel.Normal,
    label: 'Normal',
    hint: 'Kondisiyaya və inkişafa təsir etmir.',
  },
  {
    level: InstructionLevel.High,
    label: 'Ağır',
    hint: 'Hər həftə −4 kondisiya, yorğun oyunçu tez-tez zədələnir. Mövsümün yarıdan çoxu belə keçsə, 23 yaşa qədərki gənclər yayda +1 inkişaf edir, 30 yaşdan yuxarılar isə −1 əlavə zəifləyir.',
  },
]

/**
 * How hard the managed club trains between matches. The choice holds until
 * it is changed; its weekly effect is on condition, its season's effect on
 * the summer's development.
 */
export function TrainingPicker({
  value,
  onChange,
  disabled = false,
}: {
  value: InstructionLevel
  onChange: (level: InstructionLevel) => void
  disabled?: boolean
}) {
  const current = LEVELS.find((option) => option.level === value) ?? LEVELS[1]

  return (
    <div>
      <div className="grid grid-cols-3 gap-1.5">
        {LEVELS.map((option) => {
          const active = option.level === value
          return (
            <button
              key={option.level}
              type="button"
              disabled={disabled}
              aria-pressed={active}
              onClick={() => !active && onChange(option.level)}
              className={`rounded border px-2 py-1.5 text-xs font-medium transition-colors disabled:opacity-40 ${
                active ? 'border-accent bg-chalk text-[#0a0e13]' : 'border-line bg-bg text-muted hover:text-ink'
              }`}
            >
              {option.label}
            </button>
          )
        })}
      </div>
      <p className="mt-1.5 text-[0.7rem] text-muted">{current.hint}</p>
    </div>
  )
}
