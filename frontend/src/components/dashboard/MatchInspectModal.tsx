import { Link, useParams } from 'react-router-dom'

import { EventFeed } from '@/components/EventFeed'
import { Modal } from '@/components/ui/Modal'
import type { Match } from '@/types'

/** Opens the minute-by-minute log of a match that has already been played. */
export function MatchInspectModal({
  match,
  onClose,
}: {
  match: Match | null
  onClose: () => void
}) {
  const { seasonId } = useParams()

  return (
    <Modal
      open={Boolean(match)}
      title={
        match
          ? `${match.homeTeamName} ${match.homeGoals} – ${match.awayGoals} ${match.awayTeamName}`
          : ''
      }
      onClose={onClose}
    >
      {match && (
        <>
          <EventFeed
            events={match.events}
            homeTeamId={match.homeTeamId}
            emptyLabel="Bu matçda qol olmadı."
          />
          {seasonId && (
            <Link
              to={`/seasons/${seasonId}/matches/${match.id}`}
              className="mt-4 block rounded-md bg-accent/15 px-3 py-2 text-center text-sm font-semibold text-accent hover:bg-accent/25"
            >
              Statistika və oyunçu reytinqləri →
            </Link>
          )}
        </>
      )}
    </Modal>
  )
}
