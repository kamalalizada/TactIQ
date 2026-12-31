import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { Navigate, useNavigate, useParams } from 'react-router-dom'

import { competitionApi, matchApi, opponentApi, seasonApi } from '@/api/endpoints'
import { EventFeed } from '@/components/EventFeed'
import { GoalToast } from '@/components/GoalToast'
import { LivePlayersPanel } from '@/components/LivePlayersPanel'
import { PreMatchPanel, type KickOffChoice } from '@/components/PreMatchPanel'
import { LaneDuelPanel, MatchStatsPanel } from '@/components/MatchStatsPanel'
import { LivePitch } from '@/components/LivePitch'
import { DecisiveMoment } from '@/components/moments/DecisiveMoment'
import { ShootoutPanel } from '@/components/moments/ShootoutPanel'
import { Shell } from '@/components/Shell'
import { ErrorNote, Spinner } from '@/components/States'
import { SubstitutionModal } from '@/components/SubstitutionModal'
import { TacticsPanel } from '@/components/TacticsPanel'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { useLiveMatch } from '@/lib/useLiveMatch'
import {
  LiveMatchStatus,
  type LiveState,
  type MomentAnswerRequest,
  type TacticsUpdateRequest,
  type TalkTone,
} from '@/types'

const FULL_TIME = 90

export function LiveMatchPage() {
  const { matchId = '' } = useParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const { state, connected, isFinished, lastEvent, clearLastEvent, ready, apply } =
    useLiveMatch(matchId)

  const [kickedOff, setKickedOff] = useState(false)
  const [subOpen, setSubOpen] = useState(false)

  // Before kick-off the page knows only the match: the header names the save,
  // the clubs and whether it is already over.
  const header = useQuery({
    queryKey: ['match-header', matchId],
    queryFn: () => matchApi.header(matchId),
    enabled: Boolean(matchId),
  })
  const seasonId = header.data?.seasonId ?? ''
  const preview = !state && !kickedOff && Boolean(header.data) && !header.data?.match.isPlayed

  const season = useQuery({
    queryKey: ['season', seasonId],
    queryFn: () => seasonApi.get(seasonId),
    // Needed in the match too: it says whether the moments make sound.
    enabled: Boolean(seasonId),
  })
  const teams = useQuery({
    queryKey: ['teams', seasonId],
    queryFn: () => seasonApi.teams(seasonId),
    enabled: preview,
  })
  const ownId = season.data?.userTeamId ?? ''
  const ownMatches = useQuery({
    queryKey: ['team-matches', seasonId, ownId],
    queryFn: () => seasonApi.teamMatches(seasonId, ownId),
    enabled: preview && Boolean(ownId),
  })
  const report = useQuery({
    queryKey: ['opponent', seasonId],
    queryFn: () => opponentApi.next(seasonId),
    enabled: preview,
  })

  const start = useMutation({
    mutationFn: async (choice: KickOffChoice) => {
      // Join the hub group first, or the opening minutes arrive before we listen.
      await ready()
      // The server fields the club's own shape whatever is sent here.
      return matchApi.startLive(matchId, {
        style: choice.style,
        formation: '4-4-2',
        speedMultiplier: choice.speedMultiplier,
        decisiveMoments: choice.decisiveMoments,
      })
    },
    onSuccess: (next) => {
      apply(next)
      setKickedOff(true)
    },
  })

  const tactics = useMutation({
    mutationFn: (request: TacticsUpdateRequest) => matchApi.updateTactics(matchId, request),
    onSuccess: (next) => {
      apply(next)
      setSubOpen(false)
      // The squad's isStarter flags moved, so the lists must be refetched.
      queryClient.invalidateQueries({ queryKey: ['teams', next.seasonId] })
    },
  })

  const speed = useMutation({
    mutationFn: (multiplier: number) => matchApi.setSpeed(matchId, multiplier),
    onSuccess: apply,
  })

  const pause = useMutation({
    mutationFn: (paused: boolean) => (paused ? matchApi.pause(matchId) : matchApi.resume(matchId)),
    onSuccess: apply,
  })

  const finish = useMutation({
    mutationFn: () => matchApi.finish(matchId),
    onSuccess: apply,
  })

  const talk = useMutation({
    mutationFn: (tone: TalkTone) => matchApi.talk(matchId, tone),
    onSuccess: apply,
  })

  const answer = useMutation({
    mutationFn: (request: MomentAnswerRequest) => matchApi.answerMoment(matchId, request),
    onSuccess: apply,
  })

  const order = useMutation({
    mutationFn: (playerIds: string[]) => matchApi.shootoutOrder(matchId, playerIds),
    onSuccess: apply,
  })

  // Once the manager's match is in, the rest of the round is played out so the
  // week completes in one go rather than needing a second click.
  const competitionId = state?.competitionId
  const [roundSettled, setRoundSettled] = useState(false)

  useEffect(() => {
    if (!isFinished || !competitionId || roundSettled) return

    setRoundSettled(true)

    // Only this competition is advanced: the other leagues in the season keep
    // their own clock and are moved on from the dashboard.
    competitionApi
      .simulateWeek(competitionId)
      .catch(() => {
        // Nothing left to play, or the season is over; the result still stands.
      })
      .finally(() => {
        queryClient.invalidateQueries({ queryKey: ['seasons'] })
        queryClient.invalidateQueries({ queryKey: ['season'] })
        queryClient.invalidateQueries({ queryKey: ['standings'] })
        queryClient.invalidateQueries({ queryKey: ['fixtures'] })
        queryClient.invalidateQueries({ queryKey: ['my-week'] })
        queryClient.invalidateQueries({ queryKey: ['europe'] })
        queryClient.invalidateQueries({ queryKey: ['statistics'] })
        queryClient.invalidateQueries({ queryKey: ['cup'] })
      })
  }, [isFinished, competitionId, roundSettled, queryClient])

  if (!state && !start.isPending && !kickedOff) {
    // A match already played has its report, not a kick-off.
    if (header.data?.match.isPlayed) {
      return <Navigate to={`/seasons/${header.data.seasonId}/matches/${matchId}`} replace />
    }

    if (header.isError) {
      return (
        <Shell>
          <ErrorNote error={header.error} />
        </Shell>
      )
    }

    if (!header.data || season.isPending || teams.isPending) {
      return (
        <Shell>
          <Spinner />
        </Shell>
      )
    }

    const match = header.data.match
    const own = teams.data?.find((team) => team.id === ownId)
    const ownRecent = (ownMatches.data ?? [])
      .filter((m) => m.isPlayed)
      .sort((a, b) => b.weekNumber - a.weekNumber || b.day - a.day)
      .map((m) => outcomeFor(m.homeTeamId === ownId, m.homeGoals, m.awayGoals))

    return (
      <Shell>
        <PreMatchPanel
          match={match}
          seasonId={header.data.seasonId}
          own={own}
          ownRecent={ownRecent}
          report={report.data?.matchId === matchId ? report.data : undefined}
          pending={start.isPending}
          error={start.error}
          momentsByDefault={season.data?.decisiveMoments ?? true}
          onStart={(choice) => start.mutate(choice)}
        />
      </Shell>
    )
  }

  if (!state) {
    return (
      <Shell>
        <Spinner label="Matç başlayır…" />
      </Shell>
    )
  }

  const isPaused = state.status === LiveMatchStatus.Paused

  return (
    <Shell>
      <GoalToast event={lastEvent} onDone={clearLastEvent} />

      <DecisiveMoment
        state={state}
        sounds={season.data?.momentSounds ?? true}
        onAnswer={(request) => answer.mutate(request)}
        onPause={(paused) => pause.mutate(paused)}
      />

      <Scoreboard state={state} connected={connected} />

      <ShootoutPanel state={state} pending={order.isPending} onOrder={(ids) => order.mutate(ids)} />

      {/* An answer that came too late is no error: the game has played the moment and the page shows it. */}
      {order.isError && (
        <div className="mt-3">
          <ErrorNote error={order.error} />
        </div>
      )}

      {state.status === LiveMatchStatus.HalfTime && (
        <HalfTimeRoom state={state} pending={talk.isPending} onTalk={(tone) => talk.mutate(tone)} />
      )}

      {talk.isError && (
        <div className="mt-3">
          <ErrorNote error={talk.error} />
        </div>
      )}

      {state.halfTimeTalk != null && !isFinished && (
        <p className="mt-3 text-sm text-muted">
          Fasilədəki söhbət: <span className="font-semibold text-ink">{talkLabel(state)}</span>
          {state.halfTimeTalkPercent != null && (
            <span className={talkTone(state.halfTimeTalkPercent)}>
              {' '}
              ({state.halfTimeTalkPercent > 0 ? '+' : ''}
              {state.halfTimeTalkPercent}% ikinci hissədə)
            </span>
          )}
        </p>
      )}

      {isFinished && (
        <div className="mt-4 flex flex-wrap items-center gap-3">
          <button
            type="button"
            className="btn-primary"
            onClick={() => navigate(`/seasons/${state.seasonId}`)}
          >
            İdarə Panelinə qayıt
          </button>
          <span className="text-sm text-muted">
            Nəticə cədvələ yazıldı, həftənin qalan matçları oynanıldı.
          </span>
        </div>
      )}

      {finish.isError && (
        <div className="mt-3">
          <ErrorNote error={finish.error} />
        </div>
      )}

      <div className="mt-5">
        <LivePitch
          minute={state.minute}
          homeTeamId={state.homeTeamId}
          homeName={state.homeTeamName}
          awayName={state.awayTeamName}
          homePitch={state.homePitch ?? []}
          awayPitch={state.awayPitch ?? []}
          moments={state.moments ?? []}
          speed={state.speedMultiplier}
        />
      </div>

      <div className="mt-5 grid grid-cols-1 gap-5 lg:grid-cols-2">
        <MatchStatsPanel
          home={state.homeStats}
          away={state.awayStats}
          homeName={state.homeTeamName}
          awayName={state.awayTeamName}
        />
        <LaneDuelPanel lanes={state.lanes} homeName={state.homeTeamName} awayName={state.awayTeamName} />
      </div>

      <div className="mt-5 grid grid-cols-1 gap-5 lg:grid-cols-[1fr_19rem]">
        <section className="rounded-lg border border-line bg-panel p-4">
          <h3 className="mb-1 card-title">Matçın hadisələri</h3>
          <EventFeed events={state.events} homeTeamId={state.homeTeamId} newestFirst />
        </section>

        <aside className="space-y-5">
          <div className="rounded-lg border border-line bg-panel p-4">
          <h3 className="mb-4 card-title">Taktika</h3>

          <TacticsPanel
            state={state}
            disabled={isFinished}
            paused={isPaused}
            finishing={finish.isPending}
            onStyle={(style) => tactics.mutate({ style })}
            onInstructions={(instructions) => tactics.mutate({ instructions })}
            onSpeed={(multiplier) => speed.mutate(multiplier)}
            onOpenSubstitution={() => setSubOpen(true)}
            onPause={() => pause.mutate(!isPaused)}
            onFinish={() => finish.mutate()}
          />

          {tactics.isError && !subOpen && (
            <div className="mt-3">
              <ErrorNote error={tactics.error} />
            </div>
          )}
          </div>

          <LivePlayersPanel
            squad={state.squad}
            canSubstitute={!isFinished && state.substitutionsRemaining > 0}
            onSubstitute={() => setSubOpen(true)}
          />
        </aside>
      </div>

      <SubstitutionModal
        open={subOpen}
        squad={state.squad}
        remaining={state.substitutionsRemaining}
        pending={tactics.isPending}
        error={tactics.isError ? tactics.error : null}
        onClose={() => setSubOpen(false)}
        onConfirm={(playerOutId, playerInId) =>
          tactics.mutate({ substitution: { playerOutId, playerInId } })
        }
      />
    </Shell>
  )
}

/** The dressing room at half-time: three tones, each with what it tends to do. */
function HalfTimeRoom({
  state,
  pending,
  onTalk,
}: {
  state: LiveState
  pending: boolean
  onTalk: (tone: TalkTone) => void
}) {
  return (
    <section className="mt-4 rounded-lg border border-accent/40 bg-panel p-4">
      <h3 className="card-title">Fasilə: komanda ilə danışın</h3>
      <p className="mt-1 text-xs text-muted">
        Söhbət ikinci hissədə oyunçuların oyununa təsir edir. Seçməsəniz, ikinci hissə bir azdan
        özü başlayacaq. Bu arada oyunçu əvəz edə və taktikanı dəyişə bilərsiniz.
      </p>
      <div className="mt-3 grid grid-cols-1 gap-2 sm:grid-cols-3">
        {(state.talkOptions ?? []).map((option) => (
          <button
            key={option.tone}
            type="button"
            className="rounded-md border border-line bg-bg px-3 py-2 text-left transition hover:border-accent disabled:opacity-50"
            disabled={pending}
            onClick={() => onTalk(option.tone)}
          >
            <span className="block text-sm font-semibold">{option.label}</span>
            <span className="mt-0.5 block text-xs text-muted">{option.hint}</span>
          </button>
        ))}
      </div>
    </section>
  )
}

const TALK_LABELS = ['Sakit danış', 'Ruhlandır', 'Daha çox tələb et']

function talkLabel(state: LiveState): string {
  return state.halfTimeTalk != null ? (TALK_LABELS[state.halfTimeTalk] ?? '') : ''
}

function talkTone(percent: number): string {
  return percent > 0 ? 'text-win' : percent < 0 ? 'text-loss' : 'text-muted'
}

function Scoreboard({ state, connected }: { state: LiveState; connected: boolean }) {
  const finished = state.status === LiveMatchStatus.Finished

  return (
    <div className="rounded-lg border border-line bg-panel px-5 py-4">
      <div className="flex items-center justify-between gap-4">
        <TeamSide name={state.homeTeamName} logoUrl={state.homeTeamLogoUrl} align="left" />

        <div className="shrink-0 text-center">
          <div className="text-3xl font-pitch font-black sm:text-4xl">
            {state.homeGoals} <span className="text-muted">-</span> {state.awayGoals}
          </div>
          <div className="mt-0.5 text-xs font-semibold text-win">
            {finished ? 'Matç bitdi' : `${state.minute}′`}
            {state.status === LiveMatchStatus.Paused && ' · fasilə'}
            {state.status === LiveMatchStatus.HalfTime && ' · birinci hissə bitdi'}
            {state.status === LiveMatchStatus.Moment && ' · həlledici an'}
            {state.status === LiveMatchStatus.PenaltyOrder && ' · penalti seriyası'}
          </div>
          {state.shootout && (
            <div className="mt-0.5 text-xs font-semibold text-muted">
              Penaltilər: {state.shootout.homeScore}–{state.shootout.awayScore}
            </div>
          )}
        </div>

        <TeamSide name={state.awayTeamName} logoUrl={state.awayTeamLogoUrl} align="right" />
      </div>

      <div className="mt-3 flex items-center gap-3">
        <div className="h-1 flex-1 overflow-hidden rounded-full bg-bg">
          <div
            className={`h-full transition-[width] duration-500 ${finished ? 'bg-win' : 'bg-accent'}`}
            style={{ width: `${Math.min(100, (state.minute / FULL_TIME) * 100)}%` }}
          />
        </div>
        <span className="shrink-0 text-xs text-muted">
          {state.minute} / {FULL_TIME}
        </span>
      </div>

      {!connected && !finished && (
        <p className="mt-2 text-center text-xs text-draw">Yenidən qoşulur…</p>
      )}
    </div>
  )
}

function TeamSide({
  name,
  logoUrl,
  align,
}: {
  name: string
  logoUrl?: string | null
  align: 'left' | 'right'
}) {
  return (
    <div
      className={`flex min-w-0 flex-1 items-center gap-2.5 ${
        align === 'right' ? 'flex-row-reverse' : ''
      }`}
    >
      <TeamCrest name={name} logoUrl={logoUrl} size="md" />
      <span className="truncate font-semibold">{name}</span>
    </div>
  )
}

/** "W", "D" or "L" for the club whose side is given, by the score. */
function outcomeFor(home: boolean, homeGoals: number, awayGoals: number): 'W' | 'D' | 'L' {
  const scored = home ? homeGoals : awayGoals
  const conceded = home ? awayGoals : homeGoals
  return scored > conceded ? 'W' : scored < conceded ? 'L' : 'D'
}
