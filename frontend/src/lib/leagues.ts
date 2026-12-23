import type { CompetitionSummary, LeagueZones, Team } from '@/types'

/** Whether this league is the one the club plays in: same country, same tier. */
export function isClubLeague(league: CompetitionSummary, club: Pick<Team, 'country' | 'division'> | undefined) {
  return Boolean(club) && league.country === club!.country && league.division === club!.division
}

/** One band down the left edge of a table, and what it means. */
export interface Zone {
  bar: string
  label: string
}

const CHAMPIONS: Zone = { bar: 'bg-win', label: 'Çempionlar Liqası' }
const EUROPA: Zone = { bar: 'bg-accent', label: 'Avropa Liqası' }
const CONFERENCE: Zone = { bar: 'bg-draw', label: 'Konfrans Liqası' }
const PROMOTION: Zone = { bar: 'bg-win', label: 'Yüksəlmə' }
const PLAYOFF: Zone = { bar: 'bg-draw', label: 'Pley-off' }
const RELEGATION: Zone = { bar: 'bg-loss', label: 'Düşmə' }

/**
 * What a finishing place leads to, as the server reports the league's zones:
 * Europe by the country's access list, promotion from a second division, and
 * relegation only where there is a tier below. A cup win can move a European
 * place; the table shows the league's own share.
 */
export function zoneFor(rank: number, teamCount: number, zones: LeagueZones | null | undefined): Zone | null {
  if (!zones) return null
  if (rank > teamCount - zones.relegation) return RELEGATION
  if (rank <= zones.promotion) return PROMOTION
  if (rank <= zones.promotion + (zones.playoff ?? 0)) return PLAYOFF

  let edge = zones.championsLeague
  if (rank <= edge) return CHAMPIONS
  edge += zones.europaLeague
  if (rank <= edge) return EUROPA
  edge += zones.conferenceLeague
  if (rank <= edge) return CONFERENCE
  return null
}

/** The bands a table of this size actually shows, top to bottom, for its key. */
export function zonesShown(teamCount: number, zones: LeagueZones | null | undefined): Zone[] {
  const shown: Zone[] = []
  for (let rank = 1; rank <= teamCount; rank++) {
    const zone = zoneFor(rank, teamCount, zones)
    if (zone && !shown.includes(zone)) shown.push(zone)
  }
  return shown
}
