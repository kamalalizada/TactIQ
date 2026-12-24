import { Link } from 'react-router-dom'

import { TeamCrest } from '@/components/ui/TeamCrest'
import { GameMode, type CompetitionSummary, type SeasonSummary, type Team } from '@/types'
import { Icon } from '@/components/ui/Icon'

interface DashboardHeaderProps {
  league: SeasonSummary
  /** The domestic league, which supplies the week counter. */
  domestic: CompetitionSummary | undefined
  userTeam?: Team
  cupRunning: boolean
  cupFinished: boolean
  cupWinnerName?: string | null
  seasonId: string
  /** Simulating the week is the page's primary action, so it lives up here. */
  /** False while browsing another league or once the season is over. */
  canSimulate: boolean
  /** True when the manager's own match is blocking the week. */
  hasPendingUserMatch: boolean
  /** The match to play, so the header can send the manager straight to it. */
  pendingMatchId?: string
  simulating: boolean
  onSimulate: () => void
  /** Plays every remaining week, stopping at the manager's own match. */
  onSimulateSeason: () => void
  simulatingSeason: boolean
  seasonWeeksPlayed: number
  /** Every domestic league in the season, so another can be viewed. */
  leagues: CompetitionSummary[]
  onPickLeague: (competitionId: string) => void
  viewingOwnLeague: boolean
  /** The managed club's place and points, shown beside its name. */
  userRank?: number | null
  userPoints?: number | null
  totalTeams?: number
}

export function DashboardHeader({
  league,
  domestic,
  userTeam,
  cupRunning,
  cupFinished,
  cupWinnerName,
  seasonId,
  canSimulate,
  hasPendingUserMatch,
  simulating,
  onSimulate,
  onSimulateSeason,
  simulatingSeason,
  seasonWeeksPlayed,
  leagues,
  onPickLeague,
  viewingOwnLeague,
  userRank,
  userPoints,
  totalTeams,
}: DashboardHeaderProps) {
  const isManager = league.gameMode === GameMode.ManagerMode

  const round = domestic ? Math.min(domestic.currentWeek, domestic.totalWeeks) : 0
  return (
    <header className="mb-8">
      <div className="flex flex-wrap items-end justify-between gap-x-8 gap-y-5">
        <div className="flex min-w-0 items-center gap-5">
          {userTeam && <TeamCrest name={userTeam.name} logoUrl={userTeam.logoUrl} size="lg" />}

          <div className="min-w-0">
            <div className="flex flex-wrap items-center gap-x-3 gap-y-1.5 font-mono text-[0.64rem] tracking-[0.14em] text-muted uppercase">
              {leagues.length > 1 && domestic ? (
                <select
                  aria-label="Liqa seç"
                  value={domestic.id}
                  onChange={(event) => onPickLeague(event.target.value)}
                  className="rounded-[4px] border border-line bg-bg px-2 py-1 font-mono text-[0.64rem] tracking-[0.08em] text-ink uppercase outline-none focus:border-accent"
                >
                  {leagues.map((competition) => (
                    <option key={competition.id} value={competition.id}>
                      {competition.name}
                    </option>
                  ))}
                </select>
              ) : (
                <span className="text-ink">{domestic?.name ?? league.name}</span>
              )}
              {!viewingOwnLeague && <span className="text-draw">yalnız baxış</span>}
              <span aria-hidden className="text-line">/</span>
              <span>{isManager ? 'Menecer rejimi' : 'Tanrı rejimi'}</span>
            </div>

            <h1 className="mt-2 truncate font-pitch text-[2.6rem] leading-[0.9] font-black tracking-[0.005em] uppercase sm:text-[3.1rem]">
              {userTeam ? userTeam.name : 'İdarə paneli'}
            </h1>
          </div>
        </div>

        <div className="flex flex-wrap items-end gap-x-8 gap-y-4">
          {userRank !== null && userRank !== undefined && (
            <dl className="flex items-end gap-7">
              <HeaderFigure label="Yer" value={`${userRank}`} sub={totalTeams ? `/${totalTeams}` : undefined} />
              <HeaderFigure label="Xal" value={`${userPoints ?? 0}`} />
              {domestic && <HeaderFigure label="Tur" value={`${round}`} sub={`/${domestic.totalWeeks}`} />}
            </dl>
          )}

          <div className="flex flex-wrap items-center gap-2">
            {(cupRunning || cupFinished) && (
              <Link
                to={`/seasons/${seasonId}/cup`}
                title={cupFinished ? `Kubok qalibi: ${cupWinnerName}` : 'Kubok davam edir'}
                className="grid size-11 place-items-center rounded-[5px] border border-draw/40 text-draw transition-colors hover:bg-draw/10"
              >
                <Icon name="cup" label="Kubok" />
              </Link>
            )}

            <button
              type="button"
              onClick={onSimulateSeason}
              disabled={!canSimulate || simulating || simulatingSeason}
              title={
                canSimulate
                  ? 'Mövsümü sona qədər oynadır, öz matçınız gələndə dayanır'
                  : 'Öz liqanıza qayıdın'
              }
              className="btn-ghost h-11"
            >
              {simulatingSeason
                ? `Mövsüm oynanılır… (${seasonWeeksPlayed} həftə)`
                : 'Mövsümü simulyasiya et'}
            </button>

            <button
              type="button"
              onClick={onSimulate}
              disabled={!canSimulate || simulating || simulatingSeason}
              title={
                !viewingOwnLeague
                  ? 'Öz liqanıza qayıdın'
                  : hasPendingUserMatch
                    ? 'Öz matçınız gözləyir — həftə onsuz tamamlanmır'
                    : undefined
              }
              className="gradient-btn group h-11 gap-3 px-6 disabled:cursor-not-allowed disabled:opacity-40"
            >
              {simulating ? 'Oynanılır…' : 'Həftəni oynat'}
              <Icon name="chevron" size={16} className="transition-transform group-hover:translate-x-0.5" />
            </button>
          </div>
        </div>
      </div>

      {domestic && domestic.totalWeeks > 0 && (
        <div
          className="mt-6 flex h-[5px] gap-[2px]"
          role="progressbar"
          aria-valuemin={0}
          aria-valuemax={domestic.totalWeeks}
          aria-valuenow={round}
          title={`Tur ${round} / ${domestic.totalWeeks}`}
        >
          {Array.from({ length: domestic.totalWeeks }, (_, index) => (
            <span
              key={index}
              className={`flex-1 transition-colors duration-500 ${
                index < round ? 'bg-accent' : index === round ? 'bg-muted/50' : 'bg-line/70'
              }`}
            />
          ))}
        </div>
      )}
    </header>
  )
}

function HeaderFigure({ label, value, sub }: { label: string; value: string; sub?: string }) {
  return (
    <div>
      <dt className="font-mono text-[0.6rem] tracking-[0.16em] text-muted uppercase">{label}</dt>
      <dd className="mt-1 font-pitch text-[2.2rem] leading-[0.85] font-black">
        {value}
        {sub && <span className="ml-0.5 font-pitch text-base font-semibold text-muted">{sub}</span>}
      </dd>
    </div>
  )
}
