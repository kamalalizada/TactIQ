import { Link } from 'react-router-dom'

import { PlayerAvatar } from '@/components/ui/PlayerAvatar'
import { TeamCrest } from '@/components/ui/TeamCrest'
import { BOARD_GOAL_LABELS } from '@/lib/board'
import { injuryText } from '@/lib/injury'
import { roleSpots, type Spot } from '@/lib/pitch'
import {
  INSTRUCTIONS,
  Position,
  ROLE_LABELS,
  type BoardState,
  type LeagueStatistics,
  type Player,
  type StandingsRow,
  type Team,
} from '@/types'

import { Tile } from './Tile'

/** The club at a glance: how many, how old, and the three it leans on. */
export function ClubCard({ team, seasonId }: { team: Team; seasonId: string }) {
  const players = team.players
  const averageAge = players.length
    ? players.reduce((sum, p) => sum + p.age, 0) / players.length
    : 0
  const key = [...players].sort((a, b) => b.overall - a.overall).slice(0, 3)

  return (
    <Tile title="Heyət" to={`/seasons/${seasonId}/squad`}>
      <div className="flex items-end justify-between gap-3 border-b border-line/50 pb-3">
        <div className="flex items-center gap-3">
          <TeamCrest name={team.name} logoUrl={team.logoUrl} size="md" />
          <p className="font-pitch text-2xl leading-none font-bold">
            {players.length} <span className="text-base text-muted">oyunçu</span>
          </p>
        </div>
        <p className="text-right text-[0.7rem] leading-tight text-muted">
          Orta yaş
          <span className="block text-sm font-semibold text-ink">{averageAge.toFixed(1)}</span>
        </p>
      </div>

      <p className="mt-3 mb-2 font-mono text-[0.6rem] tracking-[0.14em] text-muted uppercase">Əsas oyunçular</p>
      <ul className="space-y-1.5">
        {key.map((player) => (
          <li key={player.id}>
            <Link
              to={`/seasons/${seasonId}/players/${player.id}`}
              className="flex items-center gap-3 rounded-[4px] px-2 py-1.5 transition-colors hover:bg-white/[0.04]"
            >
              <PlayerAvatar name={player.name} position={player.position} size="md" />
              <span className="min-w-0 flex-1">
                <span className="block truncate text-sm font-semibold">{player.name}</span>
                <span className="block truncate text-[0.7rem] text-muted">
                  {ROLE_LABELS[player.role]} · {player.age} yaş
                </span>
              </span>
              <span className="rating-chip">{player.overall}</span>
            </Link>
          </li>
        ))}
      </ul>
    </Tile>
  )
}

/** The shape on a small board, with how the side is told to play. */
export function TacticsTile({ team, seasonId }: { team: Team; seasonId: string }) {
  const starters = team.players.filter((p) => p.isStarter)
  const spots: Record<string, Spot> = roleSpots(
    starters.map((p) => ({ id: p.id, role: p.lineupRole ?? p.role })),
  )
  for (const p of starters) {
    if (p.pitchX !== null && p.pitchY !== null) spots[p.id] = { x: p.pitchX, y: p.pitchY }
  }

  const shown = INSTRUCTIONS.filter((i) => ['pressing', 'tempo', 'width'].includes(i.key))
  const short: Record<string, string> = { pressing: 'Presinq', tempo: 'Temp', width: 'En' }

  return (
    <Tile title="Taktika" to={`/seasons/${seasonId}/squad`} tone="pitch">
      <div className="flex gap-4">
        <div className="relative aspect-[3/4] w-24 shrink-0 overflow-hidden rounded-[4px] border border-white/15 bg-[#0b1a13]">
          <span className="absolute inset-x-0 top-1/2 h-px bg-white/20" />
          <span className="absolute top-1/2 left-1/2 size-7 -translate-1/2 rounded-full border border-white/20" />
          <span className="absolute bottom-0 left-1/2 h-3 w-10 -translate-x-1/2 border border-b-0 border-white/20" />
          {starters.map((p) => {
            const spot = spots[p.id]
            if (!spot) return null
            return (
              <span
                key={p.id}
                title={p.name}
                className={`absolute size-2 -translate-1/2 rounded-full ${
                  p.position === Position.GK ? 'bg-draw' : 'bg-white'
                }`}
                style={{ left: `${spot.x}%`, top: `${100 - spot.y}%` }}
              />
            )
          })}
        </div>

        <div className="min-w-0 flex-1">
          <p className="font-pitch text-3xl leading-none font-bold">{team.formation}</p>
          <ul className="mt-3 space-y-1.5 text-xs">
            {shown.map((instruction) => (
              <li key={instruction.key} className="flex items-center justify-between gap-2">
                <span className="text-muted">{short[instruction.key]}</span>
                <span className="rounded-[3px] border border-white/10 bg-bg/30 px-2 py-0.5 font-semibold">
                  {instruction.levels[team.instructions[instruction.key]]}
                </span>
              </li>
            ))}
          </ul>
        </div>
      </div>
    </Tile>
  )
}

/** Who is out, and for how long. */
export function MedicalTile({ team, seasonId }: { team: Team; seasonId: string }) {
  const injured = team.players.filter((p) => p.matchesInjured > 0)
  const banned = team.players.filter((p) => p.matchesSuspended > 0)
  const tired = team.players
    .filter((p) => p.isAvailable && p.isStarter && p.condition < 70)
    .sort((a, b) => a.condition - b.condition)
  const out = [...injured, ...banned]

  return (
    <Tile title="Tibb mərkəzi" to={`/seasons/${seasonId}/squad`}>
      <p className="flex items-center gap-2 text-sm font-semibold">
        <span
          className={`grid size-6 place-items-center rounded-full text-xs font-bold ${
            out.length ? 'bg-loss/20 text-loss' : 'bg-win/15 text-win'
          }`}
        >
          {out.length ? out.length : '✓'}
        </span>
        {out.length ? `${out.length} oyunçu oynaya bilmir` : 'Hamı sağlamdır'}
      </p>

      <ul className="mt-3 space-y-1.5 text-xs">
        {injured.slice(0, 3).map((p) => (
          <OutRow key={p.id} player={p} note={injuryText(p)} />
        ))}
        {banned.slice(0, 2).map((p) => (
          <OutRow key={p.id} player={p} note={`Cəza · ${p.matchesSuspended} matç`} />
        ))}
      </ul>

      <div className="mt-3 border-t border-line/50 pt-2">
        <p className="text-[0.7rem] text-muted">
          {tired.length
            ? `${tired.length} əsas oyunçunun kondisiyası 70%-dən aşağıdır`
            : 'Əsas heyətin kondisiyası yaxşıdır'}
        </p>
        <ul className="mt-2 space-y-1.5">
          {tired.slice(0, 4).map((p) => (
            <li key={p.id} className="flex items-center gap-2 text-xs">
              <span className="min-w-0 flex-1 truncate">{p.name}</span>
              <span className="h-1.5 w-16 overflow-hidden rounded-full bg-bg">
                <span
                  className={`block h-full rounded-full ${p.condition >= 55 ? 'bg-draw' : 'bg-loss'}`}
                  style={{ width: `${p.condition}%` }}
                />
              </span>
              <span className="w-7 text-right text-muted tabular-nums">{p.condition}</span>
            </li>
          ))}
        </ul>
      </div>
    </Tile>
  )
}

function OutRow({ player, note }: { player: Player; note: string }) {
  return (
    <li className="flex items-center gap-2">
      <PlayerAvatar name={player.name} position={player.position} size="xs" />
      <span className="min-w-0 flex-1 truncate">{player.name}</span>
      <span className="shrink-0 text-muted">{note}</span>
    </li>
  )
}

const AXES: { key: keyof Pick<Player, 'pace' | 'shooting' | 'passing' | 'dribbling' | 'defending' | 'physical'>; label: string }[] = [
  { key: 'pace', label: 'Sürət' },
  { key: 'shooting', label: 'Zərbə' },
  { key: 'passing', label: 'Ötürmə' },
  { key: 'dribbling', label: 'Driblinq' },
  { key: 'defending', label: 'Müdafiə' },
  { key: 'physical', label: 'Fizika' },
]

function averages(players: Player[]): number[] {
  const outfield = players.filter((p) => p.isStarter && p.position !== Position.GK)
  return AXES.map(({ key }) =>
    outfield.length ? outfield.reduce((sum, p) => sum + p[key], 0) / outfield.length : 0,
  )
}

/**
 * The eleven's outfield attributes against the average eleven of its league,
 * on one radar: the numbers behind "are we quicker, are we stronger".
 */
export function DataHubTile({
  team,
  league,
  seasonId,
}: {
  team: Team
  /** Every club of the same league and division, the manager's included. */
  league: Team[]
  seasonId: string
}) {
  const own = averages(team.players)
  const rivals = league.filter((t) => t.id !== team.id)
  const theirs = AXES.map((_, i) =>
    rivals.length ? rivals.reduce((sum, t) => sum + averages(t.players)[i], 0) / rivals.length : 0,
  )
  const gap = own.reduce((sum, v, i) => sum + v - theirs[i], 0) / AXES.length

  const verdict =
    gap >= 3
      ? { text: 'Liqadan xeyli yaxşı', tone: 'bg-win/15 text-win' }
      : gap >= 0.8
        ? { text: 'Liqadan yaxşı', tone: 'bg-win/10 text-win' }
        : gap > -0.8
          ? { text: 'Liqa səviyyəsində', tone: 'bg-draw/15 text-draw' }
          : { text: 'Liqadan zəif', tone: 'bg-loss/15 text-loss' }

  return (
    <Tile title="Məlumat mərkəzi" to={`/seasons/${seasonId}/statistics`}>
      <Radar own={own} theirs={theirs} />
      <div className="mt-2 flex items-center justify-between gap-2 text-[0.68rem]">
        <span className="flex items-center gap-3 text-muted">
          <span className="flex items-center gap-1">
            <span className="size-2 rounded-full bg-win" /> Siz
          </span>
          <span className="flex items-center gap-1">
            <span className="size-2 rounded-full border border-muted" /> Liqa
          </span>
        </span>
        <span className={`rounded-full px-2 py-0.5 font-semibold ${verdict.tone}`}>{verdict.text}</span>
      </div>
    </Tile>
  )
}

function Radar({ own, theirs }: { own: number[]; theirs: number[] }) {
  const size = 180
  const centre = size / 2
  const radius = 62
  const floor = 40
  const ceiling = 90
  const point = (value: number, index: number) => {
    const share = Math.max(0, Math.min(1, (value - floor) / (ceiling - floor)))
    const angle = -Math.PI / 2 + (index * 2 * Math.PI) / AXES.length
    return [centre + Math.cos(angle) * radius * share, centre + Math.sin(angle) * radius * share]
  }
  const polygon = (values: number[]) => values.map((v, i) => point(v, i).join(',')).join(' ')

  return (
    <svg viewBox={`0 0 ${size} ${size}`} className="mx-auto block w-full max-w-[13rem]" role="img" aria-label="Heyətin göstəriciləri liqa ortalaması ilə">
      {[0.33, 0.66, 1].map((ring) => (
        <polygon
          key={ring}
          points={AXES.map((_, i) => point(floor + (ceiling - floor) * ring, i).join(',')).join(' ')}
          fill="none"
          stroke="rgb(150 134 255 / 0.18)"
        />
      ))}
      {AXES.map((axis, i) => {
        const [x, y] = point(ceiling, i)
        const [lx, ly] = point(ceiling + 9.5, i)
        return (
          <g key={axis.key}>
            <line x1={centre} y1={centre} x2={x} y2={y} stroke="rgb(150 134 255 / 0.14)" />
            <text x={lx} y={ly} textAnchor="middle" dominantBaseline="middle" className="fill-muted text-[8.5px]">
              {axis.label}
            </text>
          </g>
        )
      })}
      <polygon points={polygon(theirs)} fill="none" stroke="#8691a0" strokeDasharray="3 3" strokeWidth="1.5" />
      <polygon points={polygon(own)} fill="rgb(60 200 124 / 0.22)" stroke="#3cc87c" strokeWidth="2" strokeLinejoin="round">
        <title>{AXES.map((a, i) => `${a.label}: ${own[i].toFixed(0)} (liqa ${theirs[i].toFixed(0)})`).join('\n')}</title>
      </polygon>
    </svg>
  )
}

/** The club's numbers in its league so far. */
export function TeamStatTile({ row }: { row: StandingsRow | undefined }) {
  const played = row?.played ?? 0
  return (
    <Tile title="Komanda">
      <p className="text-xs text-muted">Vurulan qol</p>
      <p className="font-pitch text-4xl leading-none font-bold">{row?.goalsFor ?? 0}</p>
      <div className="mt-3 grid grid-cols-2 gap-2 text-xs">
        <p>
          <span className="block text-muted">Buraxılan</span>
          <span className="font-semibold">{row?.goalsAgainst ?? 0}</span>
        </p>
        <p>
          <span className="block text-muted">Xal / oyun</span>
          <span className="font-semibold">{played ? ((row?.points ?? 0) / played).toFixed(2) : '–'}</span>
        </p>
      </div>
    </Tile>
  )
}

/**
 * The club's best scorer, or failing goals its best-rated man. Both come from
 * the league's charts, which list only the leaders; a club with no one on
 * them is shown the man it has used most instead, so the tile is not empty
 * once matches have been played.
 */
export function PlayerStatTile({
  statistics,
  teamId,
  seasonId,
  players,
}: {
  statistics: LeagueStatistics | undefined
  teamId: string
  seasonId: string
  players: Player[]
}) {
  const scorer = statistics?.topScorers.find((row) => row.teamId === teamId)
  const rated = statistics?.topRated.find((row) => row.teamId === teamId)
  const shown = scorer ?? rated
  const regular = [...players]
    .filter((player) => (player.seasonAppearances ?? 0) > 0)
    .sort((a, b) => (b.seasonAppearances ?? 0) - (a.seasonAppearances ?? 0) || b.overall - a.overall)[0]

  return (
    <Tile title="Oyunçu" to={`/seasons/${seasonId}/statistics`}>
      {!shown && regular ? (
        <Link to={`/seasons/${seasonId}/players/${regular.id}`} className="block">
          <div className="flex items-center gap-2">
            <PlayerAvatar name={regular.name} position={regular.position} size="sm" />
            <p className="min-w-0 truncate text-sm font-semibold">{regular.name}</p>
          </div>
          <p className="mt-3 text-xs text-muted">Ən çox oynayan</p>
          <p className="font-pitch text-4xl leading-none font-bold">
            {regular.seasonAppearances}
            <span className="ml-1 text-base text-muted">matç</span>
          </p>
        </Link>
      ) : shown ? (
        <Link to={`/seasons/${seasonId}/players/${shown.playerId}`} className="block">
          <div className="flex items-center gap-2">
            <PlayerAvatar name={shown.playerName} position={shown.position} size="sm" />
            <p className="min-w-0 truncate text-sm font-semibold">{shown.playerName}</p>
          </div>
          <p className="mt-3 text-xs text-muted">{scorer ? 'Klubun bombardiri' : 'Ən yüksək orta reytinq'}</p>
          <p className="font-pitch text-4xl leading-none font-bold">
            {scorer ? scorer.goals : (rated?.averageRating ?? 0).toFixed(2)}
            {scorer && <span className="ml-1 text-base text-muted">qol</span>}
          </p>
        </Link>
      ) : (
        <p className="text-sm text-muted">Hələ statistika yoxdur.</p>
      )}
    </Tile>
  )
}

/**
 * What the board wants and how far it trusts the manager, on a half dial:
 * the figure the board itself keeps, read from the club office.
 */
export function BoardTile({ board, seasonId }: { board: BoardState | undefined; seasonId: string }) {
  if (!board) return null
  const confidence = Math.max(0, Math.min(100, Math.round(board.confidence)))
  const tone = confidence >= 60 ? '#3cc87c' : confidence >= 35 ? '#e8a93c' : '#e9545c'
  const word = confidence >= 75 ? 'Çox razıdır' : confidence >= 55 ? 'Razıdır' : confidence >= 35 ? 'Narahatdır' : 'Səbri tükənir'
  const arc = Math.PI * 70
  const onTarget = board.currentRank !== null && board.currentRank <= board.targetRank

  return (
    <Tile title="İdarə heyəti" to={`/seasons/${seasonId}/club`}>
      <div className="relative mx-auto w-full max-w-[12rem]">
        <svg viewBox="0 0 180 100" className="block w-full" role="img" aria-label={`Etimad ${confidence}%`}>
          <path d="M20 90 A70 70 0 0 1 160 90" fill="none" stroke="rgb(150 134 255 / 0.16)" strokeWidth="12" strokeLinecap="round" />
          <path
            d="M20 90 A70 70 0 0 1 160 90"
            fill="none"
            stroke={tone}
            strokeWidth="12"
            strokeLinecap="round"
            strokeDasharray={`${(arc * confidence) / 100} ${arc}`}
          />
        </svg>
        <p className="absolute inset-x-0 bottom-0 text-center">
          <span className="font-pitch block text-3xl leading-none font-bold">{confidence}%</span>
          <span className="text-[0.7rem] text-muted">{word}</span>
        </p>
      </div>

      <div className="mt-3 border-t border-line/50 pt-2 text-xs">
        <p className="text-muted">Hədəf</p>
        <p className="font-semibold">{BOARD_GOAL_LABELS[board.goal]}</p>
        {board.currentRank !== null && board.goal !== 0 && (
          <p className={`mt-1 ${onTarget ? 'text-win' : 'text-loss'}`}>
            İndi {board.currentRank}-ci yer · hədəf 1–{board.targetRank}
          </p>
        )}
      </div>
    </Tile>
  )
}
