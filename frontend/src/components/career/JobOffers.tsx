import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'

import { seasonApi } from '@/api/endpoints'
import { ErrorNote } from '@/components/States'
import { TeamCrest } from '@/components/ui/TeamCrest'
import type { JobOffer } from '@/types'
import { countryName } from '@/lib/countries'

/**
 * The clubs that want the manager, each with a button to take the job. A
 * club's strength is on the same scale as his reputation: the average
 * rating of its eleven.
 */
export function JobOffers({
  seasonId,
  offers,
  reputation,
}: {
  seasonId: string
  offers: JobOffer[]
  reputation: number
}) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const accept = useMutation({
    mutationFn: (teamId: string) => seasonApi.setUserTeam(seasonId, teamId),
    onSuccess: () => {
      // A new club changes everything the app has cached about this save.
      queryClient.invalidateQueries()
      navigate(`/seasons/${seasonId}`)
    },
  })

  return (
    <section className="rounded-lg border border-accent/30 bg-accent/5 p-4">
      <h3 className="card-title">İş təklifləri</h3>
      <p className="mb-3 text-xs text-muted">
        Reputasiyanız {reputation}. Klublar ilk 11-inin orta reytinqi reputasiyanızdan ən çoxu 1 xal
        yüksək olanda təklif verir.
      </p>

      {accept.isError && (
        <div className="mb-3">
          <ErrorNote error={accept.error} />
        </div>
      )}

      <ul className="grid grid-cols-1 gap-2 sm:grid-cols-3">
        {offers.map((offer) => (
          <li
            key={offer.teamId}
            className="flex items-center gap-3 rounded-lg border border-line bg-panel px-3 py-2.5"
          >
            <TeamCrest name={offer.teamName} logoUrl={offer.logoUrl} />
            <div className="min-w-0 flex-1">
              <p className="truncate text-sm font-semibold">{offer.teamName}</p>
              <p className="text-xs text-muted">
                {countryName(offer.country)}
                {offer.division > 1 && ` · ${offer.division}-ci liqa`} · güc {offer.strength.toFixed(1)}
              </p>
            </div>
            <button
              type="button"
              disabled={accept.isPending}
              onClick={() => accept.mutate(offer.teamId)}
              className="rounded-md bg-accent px-3 py-1.5 text-xs font-semibold text-white transition-colors hover:bg-accent/85 disabled:opacity-40"
            >
              Qəbul et
            </button>
          </li>
        ))}
      </ul>
    </section>
  )
}
