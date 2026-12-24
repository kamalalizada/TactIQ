import { Link } from 'react-router-dom'

import { TeamCrest } from '@/components/ui/TeamCrest'
import { CompetitionKind, type Match } from '@/types'

import { Tile } from './Tile'

const CODES: Record<CompetitionKind, string> = {
  [CompetitionKind.League]: 'LİQ',
  [CompetitionKind.ChampionsLeague]: 'ÇL',
  [CompetitionKind.DomesticCup]: 'KUB',
  [CompetitionKind.EuropaLeague]: 'AL',
  [CompetitionKind.ConferenceLeague]: 'KL',
  [CompetitionKind.PromotionPlayoff]: 'PO',
}

const DAYS = ['B.e.', 'Ç.a.', 'Ç.', 'C.a.', 'C.', 'Ş.', 'B.']

/**
 * The club's run of matches in every competition: the last two played and
 * the next ones to come, each with its competition, the opponent, home or
 * away and, once played, the score in the colour of the result.
 */
export function FixtureSchedule({
  matches,
  teamId,
  seasonId,
}: {
  matches: Match[] | undefined
  teamId: string
  seasonId: string
}) {
  const ordered = [...(matches ?? [])].sort(
    (a, b) => a.weekNumber - b.weekNumber || a.day - b.day,
  )
  const played = ordered.filter((m) => m.isPlayed)
  const coming = ordered.filter((m) => !m.isPlayed)
  const shown = [...played.slice(-2), ...coming.slice(0, 5)]

  return (
    <Tile title="Matç təqvimi" to={`/seasons/${seasonId}/club`}>
      {shown.length === 0 ? (
        <p className="text-sm text-muted">Təqvim hələ boşdur.</p>
      ) : (
        <ul className="space-y-1">
          {shown.map((match) => (
            <FixtureRow
              key={match.id}
              match={match}
              teamId={teamId}
              seasonId={seasonId}
              next={match.id === coming[0]?.id}
            />
          ))}
        </ul>
      )}
    </Tile>
  )
}

function FixtureRow({
  match,
  teamId,
  seasonId,
  next,
}: {
  match: Match
  teamId: string
  seasonId: string
  next: boolean
}) {
  const home = match.homeTeamId === teamId
  const opponent = home
    ? { name: match.awayTeamName, logo: match.awayTeamLogoUrl }
    : { name: match.homeTeamName, logo: match.homeTeamLogoUrl }
  const own = home ? match.homeGoals : match.awayGoals
  const their = home ? match.awayGoals : match.homeGoals
  const result = !match.isPlayed ? null : own > their ? 'win' : own < their ? 'loss' : 'draw'
  const dot = { win: 'bg-win', draw: 'bg-draw', loss: 'bg-loss' }

  const row = (
    <div
      className={`grid grid-cols-[2.9rem_2.2rem_minmax(0,1fr)_1.3rem_2.7rem] items-center gap-1.5 rounded-lg px-1.5 py-1.5 text-xs ${
        match.isPlayed ? 'text-ink/75' : ''
      }`}
    >
      <span className="text-muted">
        H{match.weekNumber} <span className="text-[0.62rem]">{DAYS[(match.day || 6) - 1]}</span>
      </span>
      <span className="rounded bg-raised px-1 py-0.5 text-center text-[0.6rem] font-bold tracking-wide text-title">
        {CODES[match.kind]}
      </span>
      <span className="flex min-w-0 items-center gap-2">
        <TeamCrest name={opponent.name} logoUrl={opponent.logo} size="xs" />
        <span className="truncate font-semibold">{opponent.name}</span>
      </span>
      <span className="text-center text-muted">{home ? 'Ev' : 'Sf'}</span>
      <span className="flex items-center justify-end gap-1.5 font-semibold tabular-nums">
        {result ? (
          <>
            <span className={`size-2 rounded-full ${dot[result]}`} />
            {own}-{their}
          </>
        ) : (
          <span className="text-muted">—</span>
        )}
      </span>
    </div>
  )

  return (
    <li>
      {match.isPlayed ? (
        <Link to={`/seasons/${seasonId}/matches/${match.id}`} className="block rounded-lg hover:bg-white/[0.04]">
          {row}
        </Link>
      ) : (
        <div className={next ? 'rounded-lg bg-violet/15 ring-1 ring-violet/30' : ''}>{row}</div>
      )}
    </li>
  )
}
