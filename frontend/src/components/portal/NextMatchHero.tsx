import { Link } from 'react-router-dom'

import { PlayerAvatar } from '@/components/ui/PlayerAvatar'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { Icon } from '@/components/ui/Icon'
import { COMPETITION_TONE } from '@/lib/competitionTone'
import { ROLE_LABELS, type Match, type Player, type Team } from '@/types'

/** The days of the season week, Monday first, as a match's `day` counts them. */
export const WEEKDAYS = [
  'Bazar ertəsi',
  'Çərşənbə axşamı',
  'Çərşənbə',
  'Cümə axşamı',
  'Cümə',
  'Şənbə',
  'Bazar',
]

/**
 * The head of the portal, laid out as a matchday graphic: the manager's next
 * match across a dark pitch, the two clubs large and facing each other, the
 * way to play it beneath; beside it the man in the best form at his club, on
 * a player card. Before any match is drawn it falls back to the club alone.
 */
export function NextMatchHero({
  team,
  next,
  pending,
  seasonId,
}: {
  team: Team
  /** The club's next unplayed match in any competition. */
  next: Match | undefined
  /** True when `next` is this week's and is waiting to be played. */
  pending: boolean
  seasonId: string
}) {
  const star = inForm(team.players)

  return (
    <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_15rem]">
      <section className="relative isolate overflow-hidden rounded-[6px] border border-line/80 bg-[#0b1218]">
        <Ground />

        {next ? (
          <div className="flex h-full flex-col p-5 sm:p-7">
            <div className="flex flex-wrap items-center justify-between gap-3 font-mono text-[0.64rem] tracking-[0.14em] text-muted uppercase">
              <span className="flex items-center gap-2.5">
                <span aria-hidden className={`size-2 ${COMPETITION_TONE[next.kind] ?? 'bg-chalk'}`} />
                <span className="text-ink">{next.competitionName}</span>
                <span aria-hidden className="text-line">/</span>
                Həftə {next.weekNumber}
              </span>
              <span>
                {WEEKDAYS[(next.day || 6) - 1]} · {next.homeTeamId === team.id ? 'Ev oyunu' : 'Səfər oyunu'}
              </span>
            </div>

            <div className="my-7 grid grid-cols-[minmax(0,1fr)_auto_minmax(0,1fr)] items-center gap-3 sm:my-9 sm:gap-8">
              <Side name={next.homeTeamName} logo={next.homeTeamLogoUrl} own={next.homeTeamId === team.id} align="end" />
              <div className="text-center">
                <p className="font-pitch text-[2.6rem] leading-none font-black text-transparent [-webkit-text-stroke:1.5px_var(--color-muted)] sm:text-[3.4rem]">
                  VS
                </p>
                <p className="mt-2 font-mono text-[0.6rem] tracking-[0.16em] text-muted uppercase">
                  {pending ? 'Bu həftə' : 'Növbəti'}
                </p>
              </div>
              <Side name={next.awayTeamName} logo={next.awayTeamLogoUrl} own={next.awayTeamId === team.id} align="start" />
            </div>

            <div className="mt-auto flex flex-wrap items-center justify-center gap-2 border-t border-white/[0.06] pt-5 sm:justify-start">
              {pending && (
                <Link to={`/matches/${next.id}/live`} className="gradient-btn group gap-2.5 px-6">
                  <Icon name="play" size={14} />
                  Matçı oyna
                </Link>
              )}
              <Link to={`/seasons/${seasonId}/opponent`} className="btn-ghost gap-2 border-white/10">
                <Icon name="eye" size={15} />
                Rəqib hesabatı
              </Link>
              <Link to={`/seasons/${seasonId}/squad`} className="btn-ghost gap-2 border-white/10">
                <Icon name="pitch" size={15} />
                Heyəti qur
              </Link>
            </div>
          </div>
        ) : (
          <div className="flex items-center gap-5 p-7">
            <TeamCrest name={team.name} logoUrl={team.logoUrl} size="xl" />
            <div>
              <h2 className="font-pitch text-5xl leading-none font-black uppercase">{team.name}</h2>
              <p className="mt-3 font-mono text-[0.68rem] tracking-[0.12em] text-muted uppercase">
                Bu mövsüm qarşıda matç yoxdur
              </p>
            </div>
          </div>
        )}
      </section>

      {star && <FormCard player={star} seasonId={seasonId} />}
    </div>
  )
}

function Side({
  name,
  logo,
  own,
  align,
}: {
  name: string
  logo: string | null
  own: boolean
  align: 'start' | 'end'
}) {
  return (
    <div
      className={`flex min-w-0 flex-col items-center gap-4 text-center 2xl:flex-row 2xl:gap-5 ${
        align === 'end' ? '2xl:flex-row-reverse 2xl:text-right' : '2xl:text-left'
      }`}
    >
      <TeamCrest name={name} logoUrl={logo} size="xl" />
      <div className="w-full min-w-0 2xl:w-auto">
        <p
          className={`line-clamp-2 font-pitch text-xl leading-[0.95] font-black uppercase sm:text-[1.8rem] 2xl:text-[2rem] ${
            own ? 'text-ink' : 'text-ink/75'
          }`}
        >
          {name}
        </p>
        <p className={`mt-1.5 font-mono text-[0.58rem] tracking-[0.18em] uppercase ${own ? 'text-accent' : 'text-muted'}`}>
          {own ? 'Sizin klub' : 'Rəqib'}
        </p>
      </div>
    </div>
  )
}

/** The man in form, on a player card: rating and position in the corner as the trading cards print them. */
function FormCard({ player, seasonId }: { player: Player; seasonId: string }) {
  return (
    <Link
      to={`/seasons/${seasonId}/players/${player.id}`}
      className="group relative flex flex-col overflow-hidden rounded-[6px] border border-line/80 bg-panel p-5 transition-colors hover:border-muted/50"
    >
      <p className="font-mono text-[0.6rem] tracking-[0.18em] text-muted uppercase">Formada olan</p>

      <div className="mt-4 flex items-start justify-between">
        <div>
          <p className="font-pitch text-[3.2rem] leading-[0.8] font-black">{player.overall}</p>
          <p className="mt-1.5 font-mono text-[0.62rem] tracking-[0.12em] text-muted uppercase">Reytinq</p>
        </div>
        <PlayerAvatar name={player.name} position={player.position} size="lg" />
      </div>

      <p className="mt-5 truncate font-pitch text-[1.35rem] leading-tight font-extrabold uppercase transition-colors group-hover:text-accent">
        {player.name}
      </p>
      <p className="text-xs text-muted">
        {ROLE_LABELS[player.role]} · #{player.shirtNumber}
      </p>

      <dl className="mt-auto grid grid-cols-3 border-t border-line/80 pt-3.5 text-center">
        <CardFigure label="Form" value={player.form.toFixed(1)} />
        <CardFigure label="Əhval" value={String(Math.round(player.morale))} />
        <CardFigure label="Oyun" value={String(player.seasonAppearances ?? 0)} />
      </dl>
    </Link>
  )
}

function CardFigure({ label, value }: { label: string; value: string }) {
  return (
    <div className="border-l border-line/80 first:border-l-0">
      <dt className="font-mono text-[0.56rem] tracking-[0.14em] text-muted uppercase">{label}</dt>
      <dd className="mt-0.5 font-pitch text-xl leading-tight font-bold">{value}</dd>
    </div>
  )
}

/** The fittest man for the headline: best form among those who have played. */
function inForm(players: Player[]): Player | undefined {
  const played = players.filter((p) => (p.seasonAppearances ?? 0) > 0 && p.isAvailable)
  const pool = played.length > 0 ? played : players.filter((p) => p.isAvailable)
  return [...pool].sort((a, b) => b.form - a.form || b.overall - a.overall)[0]
}

/** A dark pitch seen from the stand: mowing stripes and the halfway markings, faint. */
function Ground() {
  return (
    <>
      <div
        aria-hidden
        className="pointer-events-none absolute inset-0 -z-20"
        style={{
          backgroundImage:
            'repeating-linear-gradient(90deg, rgb(255 255 255 / 0.018) 0 6.25%, transparent 6.25% 12.5%)',
        }}
      />
      <svg
        aria-hidden
        className="pointer-events-none absolute inset-0 -z-10 h-full w-full text-white/[0.06]"
        viewBox="0 0 800 300"
        preserveAspectRatio="xMidYMid slice"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.5"
      >
        <line x1="400" y1="0" x2="400" y2="300" />
        <circle cx="400" cy="150" r="70" />
        <circle cx="400" cy="150" r="3" fill="currentColor" />
        <rect x="-20" y="70" width="120" height="160" />
        <rect x="700" y="70" width="120" height="160" />
      </svg>
    </>
  )
}
