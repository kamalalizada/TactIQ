import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'

import { seasonApi } from '@/api/endpoints'

/** Guards against a runaway loop if the backend ever stops advancing. */
const MAX_WEEKS = 60

export type SeasonRunOutcome = { reason: 'finished'; weeksPlayed: number }

/**
 * Plays the season out week by week. There is no season-wide endpoint, so this
 * calls simulate-week repeatedly; the manager's own matches are settled along
 * with the rest, so it runs until every competition of the season, finals
 * included, is over.
 */
export function useSimulateSeason(seasonId: string) {
  const queryClient = useQueryClient()
  const [weeksPlayed, setWeeksPlayed] = useState(0)

  const run = useMutation<SeasonRunOutcome>({
    mutationFn: async () => {
      let played = 0

      for (let guard = 0; guard < MAX_WEEKS; guard++) {
        const results = await seasonApi.simulateWeek(seasonId, true)

        if (results.length > 0) {
          played++
          setWeeksPlayed(played)
        }

        // The leagues finish before the season does: the cup finals, the
        // play-offs and the European finals come in the weeks after. A week
        // with nothing in it, or one that closed every competition it played,
        // is the moment to ask the season itself whether it is over.
        const mayBeOver = results.length === 0 || results.every((result) => result.competitionFinished)
        if (mayBeOver && (await seasonApi.get(seasonId)).isFinished) break
      }

      return { reason: 'finished', weeksPlayed: played }
    },
    onSettled: () => {
      setWeeksPlayed(0)
      queryClient.invalidateQueries({ queryKey: ['seasons'] })
      queryClient.invalidateQueries({ queryKey: ['season', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['standings'] })
      queryClient.invalidateQueries({ queryKey: ['fixtures'] })
      queryClient.invalidateQueries({ queryKey: ['my-week'] })
      queryClient.invalidateQueries({ queryKey: ['europe'] })
      queryClient.invalidateQueries({ queryKey: ['statistics', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['cup', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['news', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['news-unread', seasonId] })
    },
  })

  return { run, weeksPlayed }
}
