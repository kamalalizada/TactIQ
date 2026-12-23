import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'

import { careerApi, seasonApi } from '@/api/endpoints'
import { JobOffers } from '@/components/career/JobOffers'
import { Shell } from '@/components/Shell'
import { EmptyNote, ErrorNote, Spinner } from '@/components/States'
import { RatingBar } from '@/components/ui/ProgressBar'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { isClubLeague } from '@/lib/leagues'
import { CompetitionKind, type Team } from '@/types'
import { countryName } from '@/lib/countries'

/**
 * Choosing the club to manage. The backend assigns one at random when the
 * season is created, so this screen exists to change it before kick-off.
 * Only the first summer is a free choice: after that, and after a
 * dismissal, the manager can go only where he has been offered a job.
 */
export function PickTeamPage() {
  const { seasonId = '' } = useParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const [country, setCountry] = useState<string | null>(null)

  const season = useQuery({
    queryKey: ['season', seasonId],
    queryFn: () => seasonApi.get(seasonId),
  })

  const teams = useQuery({
    queryKey: ['teams', seasonId],
    queryFn: () => seasonApi.teams(seasonId),
  })

  const career = useQuery({
    queryKey: ['career', seasonId],
    queryFn: () => careerApi.get(seasonId),
  })

  const choose = useMutation({
    mutationFn: (teamId: string) => seasonApi.setUserTeam(seasonId, teamId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['season', seasonId] })
      queryClient.invalidateQueries({ queryKey: ['seasons'] })
      queryClient.invalidateQueries({ queryKey: ['club', seasonId] })
      navigate(`/seasons/${seasonId}`)
    },
  })

  if (season.isPending || teams.isPending || career.isPending) {
    return (
      <Shell>
        <Spinner />
      </Shell>
    )
  }

  if (season.isError) {
    return (
      <Shell>
        <ErrorNote error={season.error} />
      </Shell>
    )
  }

  if (season.data?.sackedBy || (career.data && career.data.currentYear > 1)) {
    const offers = career.data?.jobOffers ?? []
    return (
      <Shell>
        <header className="mb-5">
          <h2 className="page-title">Yeni klub</h2>
          <p className="mt-0.5 text-sm text-muted">
            {season.data?.name}
            {season.data?.userTeamName && (
              <>
                <span className="mx-1.5">·</span>
                <span className="text-accent">hazırda: {season.data.userTeamName}</span>
              </>
            )}
          </p>
          {season.data?.sackedBy && (
            <p className="mt-2 rounded-lg border border-loss/30 bg-loss/10 px-3 py-2 text-sm text-loss">
              {season.data.sackedBy} idarə heyəti sizi işdən çıxardı. Sizə iş təklif edən klublardan
              birini seçin: onun idarə heyəti ilə hər şeyə yenidən başlayacaqsınız.
            </p>
          )}
        </header>

        {offers.length > 0 ? (
          <JobOffers seasonId={seasonId} offers={offers} reputation={career.data?.reputation ?? 0} />
        ) : (
          <EmptyNote>
            Hazırda sizə iş təklifi yoxdur. Mövsümün sonunda hədəfi yerinə yetirsəniz, güclü klublar
            təklif göndərəcək.
          </EmptyNote>
        )}
      </Shell>
    )
  }

  const leagues =
    season.data?.competitions.filter(
      (competition) => competition.kind === CompetitionKind.League,
    ) ?? []

  // One chip per league: a country with a second division has two.
  const picked = leagues.find((league) => league.id === country)

  const shown = (teams.data ?? [])
    .filter((team) => !picked || isClubLeague(picked, team))
    .sort((a, b) => b.teamOverall - a.teamOverall)

  return (
    <Shell>
      <header className="mb-5">
        <h2 className="page-title">Komandanı seç</h2>
        <p className="mt-0.5 text-sm text-muted">
          {season.data?.name} · İdarə etmək istədiyiniz klubu seçin
          {season.data?.userTeamName && (
            <>
              <span className="mx-1.5">·</span>
              <span className="text-accent">hazırda: {season.data.userTeamName}</span>
            </>
          )}
        </p>
        {season.data?.sackedBy && (
          <p className="mt-2 rounded-lg border border-loss/30 bg-loss/10 px-3 py-2 text-sm text-loss">
            {season.data.sackedBy} idarə heyəti sizi işdən çıxardı. Yeni klub seçin: onun idarə
            heyəti ilə hər şeyə yenidən başlayacaqsınız.
          </p>
        )}
      </header>

      <div className="mb-4 flex flex-wrap gap-1.5">
        <FilterChip active={country === null} onClick={() => setCountry(null)} label="Hamısı" />
        {leagues.map((league) => (
          <FilterChip
            key={league.id}
            active={country === league.id}
            onClick={() => setCountry(league.id)}
            label={league.name}
          />
        ))}
      </div>

      {choose.isError && (
        <div className="mb-4">
          <ErrorNote error={choose.error} />
        </div>
      )}

      {shown.length === 0 ? (
        <EmptyNote>Komanda tapılmadı.</EmptyNote>
      ) : (
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {shown.map((team) => (
            <TeamOption
              key={team.id}
              team={team}
              isCurrent={team.id === season.data?.userTeamId}
              pending={choose.isPending}
              onPick={() => choose.mutate(team.id)}
            />
          ))}
        </div>
      )}
    </Shell>
  )
}

function FilterChip({
  active,
  onClick,
  label,
}: {
  active: boolean
  onClick: () => void
  label: string
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-pressed={active}
      className={`rounded-full border px-3 py-1.5 text-xs font-medium transition-colors ${
        active
          ? 'border-violet bg-violet/15 text-ink'
          : 'border-line text-muted hover:bg-white/5 hover:text-ink'
      }`}
    >
      {label}
    </button>
  )
}

function TeamOption({
  team,
  isCurrent,
  pending,
  onPick,
}: {
  team: Team
  isCurrent: boolean
  pending: boolean
  onPick: () => void
}) {
  return (
    <button
      type="button"
      onClick={onPick}
      disabled={pending}
      className={`rounded-lg border bg-panel p-4 text-left transition-colors disabled:opacity-50 ${
        isCurrent ? 'border-violet bg-violet/5' : 'border-line hover:border-violet/60'
      }`}
    >
      <div className="mb-3 flex items-center gap-3">
        <TeamCrest name={team.name} logoUrl={team.logoUrl} size="md" />
        <div className="min-w-0">
          <p className="truncate font-semibold">{team.name}</p>
          <p className="text-xs text-muted">{countryName(team.country)}</p>
        </div>
        {isCurrent && (
          <span className="ml-auto shrink-0 text-[0.6rem] tracking-wide text-violet uppercase">
            seçili
          </span>
        )}
      </div>

      <div className="space-y-1.5">
        <RatingBar label="HÜC" value={team.attackRating} />
        <RatingBar label="MÜD" value={team.defenseRating} />
        <RatingBar label="ÜMU" value={team.teamOverall} />
      </div>
    </button>
  )
}
