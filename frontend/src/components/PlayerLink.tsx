import { Link, useParams } from 'react-router-dom'

/**
 * A player's name that opens his season page. Plain text outside a season's
 * pages, where there is no season to open it in.
 */
export function PlayerLink({
  playerId,
  name,
  className = '',
}: {
  playerId: string
  name: string
  className?: string
}) {
  const { seasonId } = useParams()
  if (!seasonId) return <span className={className}>{name}</span>

  return (
    <Link
      to={`/seasons/${seasonId}/players/${playerId}`}
      className={`hover:text-accent hover:underline ${className}`}
    >
      {name}
    </Link>
  )
}
