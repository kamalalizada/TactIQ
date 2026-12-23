import { TeamCrest } from '@/components/ui/TeamCrest'
import { zoneFor, zonesShown } from '@/lib/leagues'
import type { LeagueZones, StandingsRow } from '@/types'

/** A result as Azerbaijani tables print it: Q(ələbə), H(eç-heçə), M(əğlubiyyət). */
const FORM: Record<string, { letter: string; tone: string; word: string }> = {
  W: { letter: 'Q', tone: 'bg-win/90 text-bg', word: 'Qələbə' },
  D: { letter: 'H', tone: 'bg-draw/90 text-bg', word: 'Heç-heçə' },
  L: { letter: 'M', tone: 'bg-loss/90 text-white', word: 'Məğlubiyyət' },
}

function FormCell({ form }: { form: string }) {
  return (
    <span className="flex justify-end gap-0.5">
      {[...form].map((result, i) => {
        const f = FORM[result]
        if (!f) return null
        return (
          <span
            key={i}
            title={f.word}
            className={`inline-flex h-4 w-4 items-center justify-center rounded-sm text-[0.6rem] font-bold ${f.tone}`}
          >
            {f.letter}
          </span>
        )
      })}
    </span>
  )
}

/** Column heads as Azerbaijani tables print them, with the word behind each. */
const HEADINGS: [string, string][] = [
  ['O', 'Oyun'],
  ['Q', 'Qələbə'],
  ['H', 'Heç-heçə'],
  ['M', 'Məğlubiyyət'],
  ['VQ', 'Vurulan qol'],
  ['BQ', 'Buraxılan qol'],
  ['F', 'Fərq'],
]

export function StandingsTable({
  rows,
  userTeamId,
  /** Caps the height so a dashboard card keeps its shape; a full page sets it false. */
  scroll = true,
  /** What each end of the table leads to; without it the table has no bands. */
  zones,
}: {
  rows: StandingsRow[]
  userTeamId?: string | null
  scroll?: boolean
  zones?: LeagueZones | null
}) {
  // The dashboard card is too narrow for it; the full table shows it.
  const showForm = !scroll
  // A full-page table can afford taller rows and larger type than a card can.
  const rowHeight = scroll ? 'h-[38px]' : 'h-[52px]'
  const textSize = scroll ? 'text-sm' : 'text-base'
  const crestSize = scroll ? 'xs' : 'sm'

  return (
    <div>
      <div className={scroll ? 'scroll-list max-h-[26rem] overflow-x-auto' : 'overflow-x-auto'}>
        <table className={`w-full ${textSize}`}>
          <thead className="sticky top-0 z-10 border-b border-line bg-panel text-xs text-muted uppercase">
            <tr>
              <th className="py-2 pr-2 pl-4 text-left font-medium">#</th>
              <th className="px-2 py-2 text-left font-medium">Komanda</th>
              {HEADINGS.map(([heading, meaning]) => (
                <th key={heading} title={meaning} className="px-2 py-2 text-right font-medium">
                  {heading}
                </th>
              ))}
              <th title="Xal" className={`py-2 pl-2 text-right font-medium text-ink ${showForm ? 'pr-2' : 'pr-4'}`}>X</th>
              {showForm && (
                <th title="Son 5 nəticə, sonuncusu sağda" className="py-2 pr-4 pl-2 text-right font-medium">
                  Forma
                </th>
              )}
            </tr>
          </thead>

          <tbody>
            {rows.map((row) => {
              const isUser = row.teamId === userTeamId
              const zone = zoneFor(row.rank, rows.length, zones)

              return (
                <tr
                  key={row.teamId}
                  className={`${rowHeight} border-b border-line/60 transition-colors last:border-0 ${
                    isUser ? 'bg-accent/10' : 'hover:bg-white/5'
                  }`}
                >
                  <td className="relative py-0 pr-2 pl-4 text-muted">
                    <span
                      aria-hidden
                      className={`absolute top-0 bottom-0 left-0 w-[3px] ${zone?.bar ?? 'bg-transparent'}`}
                    />
                    {row.rank}
                  </td>
                  <td className={`px-2 font-medium ${isUser ? 'text-accent' : ''}`}>
                    <span className="flex items-center gap-2">
                      <TeamCrest name={row.teamName} logoUrl={row.logoUrl} size={crestSize} />
                      <span className="truncate">{row.teamName}</span>
                    </span>
                  </td>
                  <td className="px-2 text-right text-muted">{row.played}</td>
                  <td className="px-2 text-right">{row.won}</td>
                  <td className="px-2 text-right">{row.drawn}</td>
                  <td className="px-2 text-right">{row.lost}</td>
                  <td className="px-2 text-right text-muted">{row.goalsFor}</td>
                  <td className="px-2 text-right text-muted">{row.goalsAgainst}</td>
                  <td className="px-2 text-right text-muted">
                    {row.goalDifference > 0 ? `+${row.goalDifference}` : row.goalDifference}
                  </td>
                  <td className={`py-0 pl-2 text-right font-bold ${showForm ? 'pr-2' : 'pr-4'}`}>{row.points}</td>
                  {showForm && (
                    <td className="py-0 pr-4 pl-2">
                      <FormCell form={row.form ?? ''} />
                    </td>
                  )}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>

      <div className="mt-2.5 flex flex-wrap gap-4 text-[0.7rem] text-muted">
        {zonesShown(rows.length, zones).map((zone) => (
          <Key key={zone.label} colour={zone.bar} label={zone.label} />
        ))}
      </div>
    </div>
  )
}

function Key({ colour, label }: { colour: string; label: string }) {
  return (
    <span className="flex items-center gap-1.5">
      <span aria-hidden className={`inline-block h-2.5 w-[3px] rounded-sm ${colour}`} />
      {label}
    </span>
  )
}
