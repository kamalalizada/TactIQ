import { CompetitionKind, type SeasonRecord } from '@/types'

/** The trophy each kind of competition gives, as the record books name it. */
export const TROPHY_ICON: Record<CompetitionKind, string> = {
  [CompetitionKind.League]: '🏆',
  [CompetitionKind.DomesticCup]: '🥇',
  [CompetitionKind.ChampionsLeague]: '⭐',
  [CompetitionKind.EuropaLeague]: '🟠',
  [CompetitionKind.ConferenceLeague]: '🟢',
  [CompetitionKind.PromotionPlayoff]: '⇅',
}

/** What kind of competition it is, in a word. */
export const KIND_LABEL: Record<CompetitionKind, string> = {
  [CompetitionKind.League]: 'Liqa',
  [CompetitionKind.DomesticCup]: 'Ölkə kuboku',
  [CompetitionKind.ChampionsLeague]: 'Avropa',
  [CompetitionKind.EuropaLeague]: 'Avropa',
  [CompetitionKind.ConferenceLeague]: 'Avropa',
  [CompetitionKind.PromotionPlayoff]: 'Pley-off',
}

/** "Haaland (Man City), 31 qol", or null for a year nobody was recorded. */
export function scorerLine(record: SeasonRecord): string | null {
  if (!record.topScorerName) return null
  return `${record.topScorerName} (${record.topScorerTeamName ?? '—'}), ${record.topScorerGoals ?? 0} qol`
}

/** "Saka (Arsenal), 7.62", or null when nobody played enough to be named. */
export function awardLine(name: string | null, team: string | null, rating: number | null): string | null {
  if (!name) return null
  return `${name} (${team ?? '—'}), ${rating?.toFixed(2) ?? '—'}`
}

/** A club's wins of one competition, with the years, for a trophy cabinet. */
export interface Shelf {
  name: string
  kind: CompetitionKind
  years: number[]
}

/** Puts the honours on shelves, one per competition, the most-won first. */
export function shelves(honours: SeasonRecord[]): Shelf[] {
  const byName = new Map<string, Shelf>()

  for (const honour of honours) {
    const shelf = byName.get(honour.competitionName)
    if (shelf) shelf.years.push(honour.year)
    else byName.set(honour.competitionName, { name: honour.competitionName, kind: honour.kind, years: [honour.year] })
  }

  return [...byName.values()]
    .map((shelf) => ({ ...shelf, years: [...shelf.years].sort((a, b) => a - b) }))
    .sort((a, b) => b.years.length - a.years.length || a.kind - b.kind || a.name.localeCompare(b.name))
}
