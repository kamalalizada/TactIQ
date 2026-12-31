import { NewsKind, type NewsItem } from '@/types'

/** A mark and a colour for each kind of news, so the feed can be skimmed. */
export const NEWS_STYLE: Record<NewsKind, { icon: string; tone: string; label: string }> = {
  [NewsKind.Injury]: { icon: '✚', tone: 'text-loss', label: 'Zədə' },
  [NewsKind.Suspension]: { icon: '▮', tone: 'text-loss', label: 'Cəza' },
  [NewsKind.Signing]: { icon: '⇲', tone: 'text-win', label: 'Transfer' },
  [NewsKind.Sale]: { icon: '⇱', tone: 'text-draw', label: 'Transfer' },
  [NewsKind.BigTransfer]: { icon: '⇄', tone: 'text-accent', label: 'Transfer' },
  [NewsKind.Offer]: { icon: '✉', tone: 'text-draw', label: 'Təklif' },
  [NewsKind.Window]: { icon: '◷', tone: 'text-muted', label: 'Pəncərə' },
  [NewsKind.Contracts]: { icon: '✎', tone: 'text-draw', label: 'Müqavilə' },
  [NewsKind.Board]: { icon: '⚑', tone: 'text-accent', label: 'İdarə heyəti' },
  [NewsKind.Dismissed]: { icon: '✕', tone: 'text-loss', label: 'İdarə heyəti' },
  [NewsKind.Trophy]: { icon: '♛', tone: 'text-draw', label: 'Kubok' },
  [NewsKind.SeasonReview]: { icon: '⚑', tone: 'text-accent', label: 'Mövsüm' },
  [NewsKind.Departure]: { icon: '↗', tone: 'text-muted', label: 'Gedənlər' },
  [NewsKind.Loan]: { icon: '⇆', tone: 'text-accent', label: 'İcarə' },
  [NewsKind.Scouting]: { icon: '◎', tone: 'text-accent', label: 'Skaut' },
  [NewsKind.Promotion]: { icon: '⇅', tone: 'text-win', label: 'Yüksəlmə' },
  [NewsKind.JobOffer]: { icon: '✉', tone: 'text-accent', label: 'İş təklifi' },
  [NewsKind.TransferRequest]: { icon: '↗', tone: 'text-loss', label: 'Transfer istəyi' },
  [NewsKind.Stadium]: { icon: '▦', tone: 'text-win', label: 'Stadion' },
  [NewsKind.Promise]: { icon: '✕', tone: 'text-loss', label: 'Söz' },
  [NewsKind.Development]: { icon: '▲', tone: 'text-win', label: 'İnkişaf' },
  [NewsKind.TeamOfTheWeek]: { icon: '★', tone: 'text-accent', label: 'Həftənin komandası' },
  [NewsKind.Achievement]: { icon: '◆', tone: 'text-win', label: 'Nailiyyət' },
  [NewsKind.Academy]: { icon: '✚', tone: 'text-accent', label: 'Akademiya' },
  [NewsKind.MidSeason]: { icon: '◐', tone: 'text-accent', label: 'Mövsümün yarısı' },
  [NewsKind.PlayerOfTheMonth]: { icon: '★', tone: 'text-win', label: 'Ayın oyunçusu' },
  [NewsKind.DecisiveMoments]: { icon: '◎', tone: 'text-accent', label: 'Həlledici anlar' },
}

/** When an item happened, as the feed groups it: "1. il, 12. həftə" or "2. ilin yayı". */
export function newsWhen(item: Pick<NewsItem, 'year' | 'week'>): string {
  return item.week === 0 ? `${item.year}. ilin yayı` : `${item.year}. il, ${item.week}. həftə`
}

/** Where an item's reader goes next, if anywhere. */
export function newsLink(seasonId: string, kind: NewsKind): string | null {
  switch (kind) {
    case NewsKind.Injury:
    case NewsKind.Suspension:
    case NewsKind.Loan:
    case NewsKind.TransferRequest:
    case NewsKind.Promise:
    case NewsKind.Development:
      return `/seasons/${seasonId}/squad`
    case NewsKind.Offer:
    case NewsKind.Scouting:
    case NewsKind.Signing:
    case NewsKind.Sale:
    case NewsKind.Window:
      return `/seasons/${seasonId}/transfers`
    case NewsKind.Contracts:
    case NewsKind.Stadium:
    case NewsKind.Board:
    case NewsKind.SeasonReview:
    case NewsKind.Academy:
      return `/seasons/${seasonId}/club`
    case NewsKind.TeamOfTheWeek:
    case NewsKind.PlayerOfTheMonth:
    case NewsKind.DecisiveMoments:
      return `/seasons/${seasonId}/statistics`
    case NewsKind.Promotion:
    case NewsKind.MidSeason:
      return `/seasons/${seasonId}/table`
    case NewsKind.Achievement:
      return `/seasons/${seasonId}/career`
    case NewsKind.Dismissed:
    case NewsKind.JobOffer:
      return `/seasons/${seasonId}/pick-team`
    default:
      return null
  }
}
