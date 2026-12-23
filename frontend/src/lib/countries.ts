/**
 * Country names as the game prints them. The data stores them in English, the
 * key every query matches on; only what the manager reads is translated, and
 * a country missing here is shown as stored.
 */
const NAMES: Record<string, string> = {
  Austria: 'Avstriya',
  Belgium: 'Belçika',
  Denmark: 'Danimarka',
  England: 'İngiltərə',
  France: 'Fransa',
  Germany: 'Almaniya',
  Italy: 'İtaliya',
  Netherlands: 'Niderland',
  Portugal: 'Portuqaliya',
  Scotland: 'Şotlandiya',
  Spain: 'İspaniya',
  Switzerland: 'İsveçrə',
  Turkey: 'Türkiyə',
}

export function countryName(country: string | null | undefined): string {
  if (!country) return ''
  return NAMES[country] ?? country
}
