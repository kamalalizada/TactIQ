import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useParams } from 'react-router-dom'

import { seasonApi } from '@/api/endpoints'
import { Shell } from '@/components/Shell'
import { ErrorNote, Spinner } from '@/components/States'
import type { SeasonSettingsRequest, SeasonSummary } from '@/types'

/**
 * The save's own settings. For now these are the decisive moments of the
 * manager's live matches and their sound (docs/decisions.md, Q33); the
 * pre-match screen can still turn the moments off for one match.
 */
export function SettingsPage() {
  const { seasonId = '' } = useParams()
  const queryClient = useQueryClient()

  const season = useQuery({
    queryKey: ['season', seasonId],
    queryFn: () => seasonApi.get(seasonId),
  })

  const save = useMutation({
    mutationFn: (request: SeasonSettingsRequest) => seasonApi.updateSettings(seasonId, request),
    onSuccess: (next: SeasonSummary) => {
      queryClient.setQueryData(['season', seasonId], next)
      queryClient.invalidateQueries({ queryKey: ['seasons'] })
    },
  })

  if (season.isPending) {
    return (
      <Shell>
        <Spinner />
      </Shell>
    )
  }

  if (season.isError) {
    return (
      <Shell>
        <h2 className="page-title mb-6">Ayarlar</h2>
        <ErrorNote error={season.error} />
      </Shell>
    )
  }

  const moments = season.data.decisiveMoments ?? true
  const sounds = season.data.momentSounds ?? true

  return (
    <Shell>
      <h2 className="page-title mb-6">Ayarlar</h2>

      <section className="rounded-lg border border-line bg-panel p-5">
        <h3 className="card-title">Həlledici anlar</h3>
        <p className="mt-1 text-sm text-muted">
          Canlı matçda böyük fürsət və ya penalti olanda oyun dayanır: öz zərbələrinizi siz
          vurursunuz, rəqibin penaltisində qapıçınızı siz idarə edirsiniz. Bərabər bitən kubok
          qarşılaşmasının penalti seriyası da sizin əlinizdədir.
        </p>

        <div className="mt-4 space-y-3">
          <Toggle
            label="Həlledici anlar"
            hint="Bağlı olsa, bütün zərbələri oyun özü oynayır. Matçdan əvvəl hər matç üçün ayrıca da seçmək olar."
            on={moments}
            disabled={save.isPending}
            onChange={(value) => save.mutate({ decisiveMoments: value })}
          />
          <Toggle
            label="Səs"
            hint="Tribunanın səsi, zərbə və qol anında gurultu."
            on={sounds}
            disabled={save.isPending}
            onChange={(value) => save.mutate({ momentSounds: value })}
          />
        </div>

        {save.isError && (
          <div className="mt-3">
            <ErrorNote error={save.error} />
          </div>
        )}
      </section>
    </Shell>
  )
}

function Toggle({
  label,
  hint,
  on,
  disabled,
  onChange,
}: {
  label: string
  hint: string
  on: boolean
  disabled: boolean
  onChange: (value: boolean) => void
}) {
  return (
    <div className="flex items-start justify-between gap-4 rounded-md border border-line bg-bg px-4 py-3">
      <div className="min-w-0">
        <p className="text-sm font-semibold">{label}</p>
        <p className="mt-0.5 text-xs text-muted">{hint}</p>
      </div>
      <button
        type="button"
        role="switch"
        aria-checked={on}
        aria-label={label}
        disabled={disabled}
        onClick={() => onChange(!on)}
        className={`relative h-6 w-11 shrink-0 rounded-full transition-colors disabled:opacity-50 ${
          on ? 'bg-accent' : 'bg-line'
        }`}
      >
        <span
          className={`absolute top-0.5 h-5 w-5 rounded-full bg-white shadow transition-transform ${
            on ? 'translate-x-5' : 'translate-x-0.5'
          }`}
        />
      </button>
    </div>
  )
}
