import { useMutation, useQueryClient } from '@tanstack/react-query'

import { clubApi } from '@/api/endpoints'
import { ErrorNote } from '@/components/States'
import type { Player } from '@/types'

/** Mirrors `Simulation/Promises.cs` and `PlayerSpirit.NeutralMorale`. */
const PROMISE_LIFT = 8
const PROMISE_KEPT = 4
const PROMISE_BROKEN = -12
const NEUTRAL_MORALE = 65

/**
 * Tells an unhappy player he will play in the next match: a lift now, more if
 * he does, a grudge for the season if he is fit and left out. The backend
 * decides; this shows the manager the stakes before he makes the promise.
 */
export function PromisePanel({ seasonId, player }: { seasonId: string; player: Player }) {
  const queryClient = useQueryClient()
  const promise = useMutation({
    mutationFn: () => clubApi.promise(seasonId, player.id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['teams', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['club', seasonId] })
    },
  })

  if (player.loanedFromTeamId) return null

  let status: { text: string; tone: string } | null = null
  if (player.promiseBroken) status = { text: 'Bu mövsüm sözünüzə artıq inanmır.', tone: 'text-loss' }
  else if (player.playingTimePromised)
    status = { text: 'Söz verilib: növbəti matçda oynamalıdır, yoxsa küsəcək.', tone: 'text-draw' }
  else if (player.morale >= NEUTRAL_MORALE) status = { text: 'Razıdır, sözə ehtiyacı yoxdur.', tone: 'text-muted' }
  else if (!player.isAvailable) status = { text: 'Növbəti matçda oynaya bilməz.', tone: 'text-muted' }

  return (
    <section className="rounded-lg border border-line bg-panel p-4">
      <h3 className="mb-1 card-title">Oyunçu ilə söhbət</h3>
      {status ? (
        <p className={`text-xs ${status.tone}`}>{status.text}</p>
      ) : (
        <>
          <p className="mb-2 text-[0.7rem] text-muted">
            Növbəti matçda oynayacağına söz verin: əhvalı dərhal +{PROMISE_LIFT}, oynasa daha +
            {PROMISE_KEPT}. Oynaya bilə-bilə oynamasa, {PROMISE_BROKEN} və bu mövsüm başqa sözə
            inanmayacaq.
          </p>
          <button
            type="button"
            disabled={promise.isPending}
            onClick={() => promise.mutate()}
            className="w-full rounded bg-violet px-3 py-1.5 text-sm font-semibold text-white hover:bg-violet/85 disabled:cursor-not-allowed disabled:bg-white/5 disabled:text-muted"
          >
            Oynayacağına söz ver
          </button>
        </>
      )}
      {promise.isError && <ErrorNote error={promise.error} />}
    </section>
  )
}
