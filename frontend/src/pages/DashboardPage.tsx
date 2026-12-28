import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'

import { clubApi, domesticCupApi, seasonApi } from '@/api/endpoints'

import {
  DashboardHeader,
  DomesticCupCard,
  FixturesCard,
  KnockoutMini,
  LeadersCard,
  MatchInspectModal,
  PressCard,
  SeasonBanner,
  TransferCard,
} from '@/components/dashboard'
import {
  BoardTile,
  ClubCard,
  DataHubTile,
  FixtureSchedule,
  InboxPanel,
  MedicalTile,
  NextMatchHero,
  PlayerStatTile,
  StandingsPanel,
  TacticsTile,
  TeamStatTile,
} from '@/components/portal'
import { RolloverModal } from '@/components/career/RolloverModal'
import { Shell } from '@/components/Shell'
import { ErrorNote, Spinner } from '@/components/States'
import { useDashboard } from '@/hooks/useDashboard'
import { useSimulateSeason } from '@/hooks/useSimulateSeason'
import { lastLeague } from '@/lib/lastLeague'

export function DashboardPage() {
  const {
    seasonId,
    season,
    standings,
    fixtures,
    cup,
    statistics,
    teams,
    transferWindow,
    transferOffers,
    career,
    nextSeason,
    rollover,
    setRollover,
    data,
    domestic,
    leagues,
    week,
    userTeam,
    pendingUserMatch,
    champion,
    cupRunning,
    userStandingsRow,
    totalTeams,
    viewingOwnLeague,
    simulate,
    setViewedWeek,
    setPickedLeagueId,
    inspected,
    setInspected,
  } = useDashboard()

  const seasonRun = useSimulateSeason(seasonId)

  // The club's run of matches in every competition, for the hero and the
  // schedule; it moves whenever a week is played, as the dashboard does.
  const schedule = useQuery({
    queryKey: ['team-matches', seasonId, userTeam?.id, week],
    queryFn: () => seasonApi.teamMatches(seasonId, userTeam!.id),
    enabled: Boolean(userTeam),
  })

  // The country cups, played inside the season; a save from before them has none.
  const cups = useQuery({
    queryKey: ['cups', seasonId, week],
    queryFn: () => domesticCupApi.list(seasonId),
  })

  // The board's goal and confidence, from the same office the club page reads.
  const office = useQuery({
    queryKey: ['club', seasonId],
    queryFn: () => clubApi.get(seasonId),
    enabled: Boolean(userTeam),
    retry: false,
  })


  // Statistics rows name a team but carry no crest, so it is resolved here.
  const crestFor = (teamId: string) =>
    teams.data?.find((team) => team.id === teamId)?.logoUrl ?? null

  if (season.isPending) {
    return (
      <Shell wide>
        <Spinner />
      </Shell>
    )
  }

  if (season.isError || !data) {
    // A remembered season can be deleted from elsewhere; offer a way back
    // rather than leaving the manager on a dead page.
    lastLeague.clear(seasonId)

    return (
      <Shell wide>
        <div className="mx-auto max-w-md pt-10 text-center">
          <ErrorNote error={season.error ?? new Error('Mövsüm tapılmadı.')} />
          <p className="mt-3 text-sm text-muted">
            Bu mövsüm silinmiş və ya mövcud deyil.
          </p>
          <Link to="/" className="btn-primary mt-5">
            Mövsümlərə qayıt
          </Link>
        </div>
      </Shell>
    )
  }

  const nextMatch =
    pendingUserMatch ??
    [...(schedule.data ?? [])]
      .filter((match) => !match.isPlayed)
      .sort((a, b) => a.weekNumber - b.weekNumber || a.day - b.day)[0]

  const leagueTeams = userTeam
    ? (teams.data ?? []).filter(
        (team) => team.country === userTeam.country && team.division === userTeam.division,
      )
    : []

  return (
    <Shell wide>
      <DashboardHeader
        league={data}
        domestic={domestic}
        userTeam={userTeam}
        cupRunning={Boolean(cupRunning)}
        cupFinished={Boolean(cup.data?.finished)}
        cupWinnerName={cup.data?.winnerTeamName}
        seasonId={seasonId}
        canSimulate={!data.isFinished && viewingOwnLeague}
        hasPendingUserMatch={Boolean(pendingUserMatch)}
        pendingMatchId={pendingUserMatch?.id}
        simulating={simulate.isPending}
        onSimulate={() => simulate.mutate()}
        onSimulateSeason={() => seasonRun.run.mutate()}
        simulatingSeason={seasonRun.run.isPending}
        seasonWeeksPlayed={seasonRun.weeksPlayed}
        leagues={leagues ?? []}
        onPickLeague={setPickedLeagueId}
        viewingOwnLeague={viewingOwnLeague}
        userRank={data.userTeamId ? (userStandingsRow?.rank ?? null) : null}
        userPoints={userStandingsRow?.points ?? null}
        totalTeams={totalTeams}
      />

      {data.sackedBy && !data.userTeamId && (
        <div className="mb-6 flex flex-wrap items-center justify-between gap-3 rounded-[5px] border border-loss/30 bg-loss/10 px-4 py-3 text-sm">
          <span className="text-loss">
            {data.sackedBy} idarə heyəti sizi işdən çıxardı. Save davam edir: yeni klub seçin.
          </span>
          <Link to={`/seasons/${seasonId}/pick-team`} className="btn-primary">
            Yeni klub seç
          </Link>
        </div>
      )}

      {data.isFinished && (
        <SeasonBanner
          champion={champion}
          cupStarted={Boolean(cup.data?.started)}
          seasonId={seasonId}
          canAdvance={career.data?.canAdvance}
          onNextSeason={() => nextSeason.mutate()}
          advancing={nextSeason.isPending}
        />
      )}

      {simulate.isError && (
        <div className="mb-4">
          <ErrorNote error={simulate.error} />
        </div>
      )}

      {/*
        The portal reads as a laid-out page, not a grid of boxes: the next
        match across the top, the club's week in open sections below it, and
        the league table as the one rail down the right.
      */}
      <div className="grid grid-cols-1 items-start gap-x-10 gap-y-10 xl:grid-cols-[minmax(0,1fr)_21rem] 2xl:grid-cols-[minmax(0,1fr)_23rem]">
        <div className="min-w-0 space-y-10">
          {userTeam && (
            <NextMatchHero
              team={userTeam}
              next={nextMatch}
              pending={Boolean(pendingUserMatch) && nextMatch?.id === pendingUserMatch?.id}
              seasonId={seasonId}
            />
          )}

          <div className={`grid gap-x-10 gap-y-10 ${userTeam ? 'lg:grid-cols-[minmax(0,1.1fr)_minmax(0,1fr)]' : ''}`}>
            {userTeam && <FixtureSchedule matches={schedule.data} teamId={userTeam.id} seasonId={seasonId} />}
            <InboxPanel seasonId={seasonId} />
          </div>

          {userTeam && (
            <>
              <div className="grid grid-cols-1 gap-x-8 gap-y-10 md:grid-cols-2 2xl:grid-cols-3">
                <TacticsTile team={userTeam} seasonId={seasonId} />
                <MedicalTile team={userTeam} seasonId={seasonId} />
                <DataHubTile team={userTeam} league={leagueTeams} seasonId={seasonId} />
              </div>

              <div className="grid grid-cols-1 gap-x-8 gap-y-10 md:grid-cols-2 2xl:grid-cols-4">
                <ClubCard team={userTeam} seasonId={seasonId} />
                <TeamStatTile row={userStandingsRow} />
                <PlayerStatTile
                  statistics={statistics.data}
                  teamId={userTeam.id}
                  seasonId={seasonId}
                  players={userTeam.players}
                />
                {office.data?.board && <BoardTile board={office.data.board} seasonId={seasonId} />}
              </div>

              <div className="grid grid-cols-1 items-start gap-6 md:grid-cols-2">
                <PressCard seasonId={seasonId} />
                <TransferCard state={transferWindow.data} offers={transferOffers.data} seasonId={seasonId} />
              </div>
            </>
          )}

          <div className="grid grid-cols-1 items-start gap-6 md:grid-cols-2">
            <FixturesCard
              fixtures={fixtures}
              week={week}
              totalWeeks={domestic?.totalWeeks ?? 0}
              pendingUserMatch={pendingUserMatch}
              onWeekChange={setViewedWeek}
              onInspect={setInspected}
            />
            <div className="space-y-6">
              <LeadersCard statistics={statistics.data} seasonId={seasonId} crestFor={crestFor} />
              {cups.data && cups.data.length > 0 ? (
                <DomesticCupCard cups={cups.data} seasonId={seasonId} userTeamId={data.userTeamId} />
              ) : (
                <KnockoutMini bracket={cup.data} seasonId={seasonId} seasonFinished={data.isFinished} />
              )}
            </div>
          </div>
        </div>

        <aside className="min-w-0 xl:sticky xl:top-20">
          <StandingsPanel
            name={domestic?.name}
            standings={standings}
            userTeamId={data.userTeamId}
            zones={domestic?.zones}
            seasonId={seasonId}
          />
        </aside>
      </div>

      <MatchInspectModal match={inspected} onClose={() => setInspected(null)} />

      <RolloverModal summary={rollover} onClose={() => setRollover(null)} />
    </Shell>
  )
}
