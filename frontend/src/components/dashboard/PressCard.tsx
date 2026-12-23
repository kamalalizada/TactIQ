import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { clubApi } from '@/api/endpoints'
import { ErrorNote } from '@/components/States'
import type { PressResult } from '@/types'

/**
 * The press conference after the manager's latest match: two or three
 * answers, each with what it will do. Hidden when there is nothing to say.
 */
export function PressCard({ seasonId }: { seasonId: string }) {
  const queryClient = useQueryClient()
  const press = useQuery({
    queryKey: ['press', seasonId],
    queryFn: () => clubApi.press(seasonId),
  })
  const [result, setResult] = useState<PressResult | null>(null)

  const answer = useMutation({
    mutationFn: (choice: Parameters<typeof clubApi.answerPress>[1]) => clubApi.answerPress(seasonId, choice),
    onSuccess: (r) => {
      setResult(r)
      queryClient.invalidateQueries({ queryKey: ['press', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['club', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['season', seasonId] })
    },
  })

  const conference = press.data

  if (result) {
    return (
      <section className="glass-card">
        <h3 className="mb-1.5 card-title">Mətbuat konfransı</h3>
        <p className="text-sm">{result.message}</p>
        <p className="mt-1.5 text-xs text-muted">
          {result.playersLifted > 0 && <span className="text-win">{result.playersLifted} oyunçunun əhvalı qalxdı. </span>}
          {result.playersHurt > 0 && <span className="text-loss">{result.playersHurt} oyunçunun əhvalı düşdü. </span>}
          {result.confidenceChange !== 0 && (
            <span className={result.confidenceChange > 0 ? 'text-win' : 'text-loss'}>
              İdarə heyətinin etimadı {result.confidenceChange > 0 ? '+' : ''}
              {result.confidenceChange}.
            </span>
          )}
        </p>
        <button
          type="button"
          onClick={() => setResult(null)}
          className="mt-2 text-xs text-accent hover:underline"
        >
          Bağla
        </button>
      </section>
    )
  }

  if (!conference?.available) return null

  const outcome =
    conference.goalsFor! > conference.goalsAgainst!
      ? 'text-win'
      : conference.goalsFor === conference.goalsAgainst
        ? 'text-draw'
        : 'text-loss'

  return (
    <section className="glass-card">
      <h3 className="mb-1 card-title">Mətbuat konfransı</h3>
      <p className="mb-2.5 text-xs text-muted">
        {conference.competition} · {conference.atHome ? 'evdə' : 'səfərdə'} {conference.opponent}:{' '}
        <span className={`font-bold tabular-nums ${outcome}`}>
          {conference.goalsFor}–{conference.goalsAgainst}
        </span>
        . Jurnalistlər matç haqqında fikrinizi soruşur.
      </p>
      <div className="space-y-2">
        {conference.options.map((o) => (
          <button
            key={o.answer}
            type="button"
            disabled={answer.isPending}
            onClick={() => answer.mutate(o.answer)}
            className="w-full rounded border border-line/70 px-3 py-2 text-left hover:border-accent/70 hover:bg-white/5 disabled:cursor-wait disabled:opacity-60"
          >
            <span className="block text-sm font-semibold">{o.label}</span>
            <span className="block text-[0.7rem] text-muted">{o.hint}</span>
          </button>
        ))}
      </div>
      {answer.isError && <ErrorNote error={answer.error} />}
      <p className="mt-2 text-[0.7rem] text-muted">
        Cavab verməsəniz heç nə dəyişmir. Hər matçdan sonra bir dəfə danışmaq olar.
      </p>
    </section>
  )
}
