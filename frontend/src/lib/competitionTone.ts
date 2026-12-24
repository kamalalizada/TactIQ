import { CompetitionKind } from '@/types'

/**
 * The colour each competition is marked with across the game, as a
 * broadcaster brands its nights: the league plain, each European cup in the
 * colour its football is known by, the cup and the play-off in their own.
 * Used only as a small mark beside the competition's name, never as a fill.
 */
export const COMPETITION_TONE: Record<CompetitionKind, string> = {
  [CompetitionKind.League]: 'bg-chalk',
  [CompetitionKind.ChampionsLeague]: 'bg-[#4f7dff]',
  [CompetitionKind.DomesticCup]: 'bg-loss',
  [CompetitionKind.EuropaLeague]: 'bg-[#f08a24]',
  [CompetitionKind.ConferenceLeague]: 'bg-win',
  [CompetitionKind.PromotionPlayoff]: 'bg-accent',
}
