import { Link } from 'react-router-dom'

import { Icon } from '@/components/ui/Icon'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { CUP_ROUND_LABELS, type DomesticCup, type Match } from '@/types'

/**
 * The manager's own domestic cup at a glance: the tie to come, or how the run
 * ended. Cups are played inside the season now, on day 3 of the weeks with no
 * European night, so this reads the draw as it stands rather than waiting for
 * the league to end.
 */
export function DomesticCupCard({
  cups,
  seasonId,
  userTeamId,
}: {
  cups: DomesticCup[]
  seasonId: string
  userTeamId: string | null
}) {
  const cup = cups.find((c) => c.userEntered) ?? cups[0]

  return (
    <section className="glass-card flex flex-1 flex-col">
      <header className="mb-3 flex items-baseline justify-between gap-2">
        <h3 className="card-title">{cup?.name ?? 'Ölkə kuboku'}</h3>
        <Link to={`/seasons/${seasonId}/cups`} className="text-xs text-accent hover:underline">
          Püşkə bax →
        </Link>
      </header>

      {cup ? <CupStatus cup={cup} userTeamId={userTeamId} /> : (
        <p className="py-6 text-center text-xs text-muted">Bu mövsüm kubok yoxdur.</p>
      )}
    </section>
  )
}

function CupStatus({ cup, userTeamId }: { cup: DomesticCup; userTeamId: string | null }) {
  const own = cup.rounds
    .flatMap((round) => round.matches.map((match) => ({ round: round.round, week: round.week, match })))
    .filter(({ match }) => match.homeTeamId === userTeamId || match.awayTeamId === userTeamId)

  if (cup.winnerTeamName) {
    const won = cup.winnerTeamId === userTeamId
    return (
      <p className="flex items-center justify-center gap-2 rounded border border-draw/40 bg-draw/10 py-2 text-sm">
        <Icon name="cup" size={15} className="text-draw" />
        <span className="font-bold text-draw">
          {won ? 'Kuboku qazandınız!' : `Qalib: ${cup.winnerTeamName}`}
        </span>
      </p>
    )
  }

  if (!cup.userEntered) {
    return <p className="py-4 text-center text-xs text-muted">Klubunuz bu kubokda iştirak etmir.</p>
  }

  const next = own.find(({ match }) => !match.isPlayed)
  const last = [...own].reverse().find(({ match }) => match.isPlayed)

  if (!cup.userStillIn) {
    return (
      <div className="py-2 text-center">
        <p className="text-sm font-semibold text-loss">Kubokdan çıxdınız</p>
        {last && (
          <p className="mt-1 text-xs text-muted">
            {CUP_ROUND_LABELS[last.round]}: <Score match={last.match} />
          </p>
        )}
      </div>
    )
  }

  if (next) {
    const opponentIsHome = next.match.homeTeamId !== userTeamId
    const opponent = opponentIsHome ? next.match.homeTeamName : next.match.awayTeamName
    const logo = opponentIsHome ? next.match.homeTeamLogoUrl : next.match.awayTeamLogoUrl

    return (
      <div>
        <p className="kicker">
          {CUP_ROUND_LABELS[next.round]} · {next.week}. həftə
        </p>
        <div className="mt-2 flex items-center gap-3">
          <TeamCrest name={opponent} logoUrl={logo} size="md" />
          <div className="min-w-0">
            <p className="truncate font-semibold">{opponent}</p>
            <p className="text-xs text-muted">{opponentIsHome ? 'Səfər oyunu' : 'Ev oyunu'} · tək matç</p>
          </div>
        </div>
        {last && (
          <p className="mt-3 text-xs text-muted">
            Əvvəlki tur: <Score match={last.match} />
          </p>
        )}
      </div>
    )
  }

  // Still in, nothing drawn yet: a bye, or the next round not drawn.
  return (
    <div className="py-2 text-center">
      <p className="text-sm font-semibold text-win">Hələ yarışdasınız</p>
      <p className="mt-1 text-xs text-muted">
        {last
          ? `Əvvəlki tur: ${last.match.homeTeamName} ${last.match.homeGoals}–${last.match.awayGoals} ${last.match.awayTeamName}. Növbəti turun püşkü gözlənilir.`
          : 'Güclü klublar ilk turlarda oynamır: püşkünüz sonrakı mərhələdədir.'}
      </p>
    </div>
  )
}

function Score({ match }: { match: Match }) {
  const penalties =
    match.homePenalties != null && match.awayPenalties != null
      ? ` (pen. ${match.homePenalties}–${match.awayPenalties})`
      : ''

  return (
    <span className="text-ink">
      {match.homeTeamName} {match.homeGoals}–{match.awayGoals} {match.awayTeamName}
      {penalties}
    </span>
  )
}
