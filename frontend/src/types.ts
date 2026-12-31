// Mirrors the DTOs exposed by TactIQ.API.

export const GameMode = { GodMode: 0, ManagerMode: 1 } as const
export type GameMode = (typeof GameMode)[keyof typeof GameMode]

export const Position = { GK: 0, DEF: 1, MID: 2, FWD: 3 } as const
export type Position = (typeof Position)[keyof typeof Position]

/**
 * Where a player actually belongs. Position says which line of a formation a
 * player fills; this says whereabouts in that line, so a left-back fielded on
 * the right is a worse left-back rather than simply a defender.
 */
export const PlayerRole = {
  GK: 0,
  LB: 1,
  CB: 2,
  RB: 3,
  CDM: 4,
  CM: 5,
  CAM: 6,
  LM: 7,
  RM: 8,
  LW: 9,
  ST: 10,
  RW: 11,
  // Wing-backs come after the rest so stored roles keep their meaning.
  LWB: 12,
  RWB: 13,
} as const
export type PlayerRole = (typeof PlayerRole)[keyof typeof PlayerRole]

/** The short label football uses for each role, as it is printed on a shirt. */
export const ROLE_LABELS: Record<PlayerRole, string> = {
  [PlayerRole.GK]: 'GK',
  [PlayerRole.LB]: 'LB',
  [PlayerRole.CB]: 'CB',
  [PlayerRole.RB]: 'RB',
  [PlayerRole.CDM]: 'CDM',
  [PlayerRole.CM]: 'CM',
  [PlayerRole.CAM]: 'CAM',
  [PlayerRole.LM]: 'LM',
  [PlayerRole.RM]: 'RM',
  [PlayerRole.LW]: 'LW',
  [PlayerRole.ST]: 'ST',
  [PlayerRole.RW]: 'RW',
  [PlayerRole.LWB]: 'LWB',
  [PlayerRole.RWB]: 'RWB',
}

export const TacticalStyle = { Defensive: 0, Balanced: 1, Attacking: 2 } as const
export type TacticalStyle = (typeof TacticalStyle)[keyof typeof TacticalStyle]

export const MatchEventType = {
  Goal: 0,
  YellowCard: 1,
  RedCard: 2,
  Substitution: 3,
  Injury: 4,
  Assist: 5,
  Save: 6,
  ShotOffTarget: 7,
  Penalty: 8,
  OwnGoal: 9,
  TacticChange: 10,
} as const
export type MatchEventType = (typeof MatchEventType)[keyof typeof MatchEventType]

export const LiveMatchStatus = {
  Running: 0,
  Paused: 1,
  Finished: 2,
  HalfTime: 3,
  /** Stopped at a decisive moment, waiting for the manager to play it. */
  Moment: 4,
  /** Level after ninety minutes of a tie: the manager sets his order of takers. */
  PenaltyOrder: 5,
} as const
export type LiveMatchStatus = (typeof LiveMatchStatus)[keyof typeof LiveMatchStatus]

/** Mirrors Domain/Enums/CupRound.cs. Stored as numbers: new rounds go at the end. */
export const CupRound = {
  GroupStage: 0,
  RoundOf16: 1,
  QuarterFinal: 2,
  SemiFinal: 3,
  Final: 4,
  LeaguePhase: 5,
  KnockoutPlayoff: 6,
  FirstRound: 7,
  RoundOf32: 8,
} as const
export type CupRound = (typeof CupRound)[keyof typeof CupRound]

export const CUP_ROUND_LABELS: Record<CupRound, string> = {
  0: 'Qrup mərhələsi',
  1: '1/8 final',
  2: '1/4 final',
  3: '1/2 final',
  4: 'Final',
  5: 'Liqa mərhələsi',
  6: 'Pley-off',
  7: 'Birinci tur',
  8: '1/16 final',
}

/** A season now holds several competitions rather than being one table. Mirrors Domain/Enums/CompetitionKind.cs. */
export const CompetitionKind = {
  League: 0,
  ChampionsLeague: 1,
  DomesticCup: 2,
  EuropaLeague: 3,
  ConferenceLeague: 4,
  PromotionPlayoff: 5,
} as const
export type CompetitionKind = (typeof CompetitionKind)[keyof typeof CompetitionKind]

export const COMPETITION_LABELS: Record<CompetitionKind, string> = {
  0: 'Liqa',
  1: 'Çempionlar Liqası',
  2: 'Ölkə kuboku',
  3: 'Avropa Liqası',
  4: 'Konfrans Liqası',
  5: 'Yüksəlmə pley-off-u',
}

/** One country's cup. Mirrors DomesticCups/DomesticCupDtos.cs. */
export interface DomesticCup {
  id: string
  name: string
  country: string
  currentRound: CupRound | null
  winnerTeamId: string | null
  winnerTeamName: string | null
  /** Whether the manager's club entered this cup. */
  userEntered: boolean
  /** Whether the manager's club is still in it. */
  userStillIn: boolean
  rounds: DomesticCupRound[]
}

export interface DomesticCupRound {
  round: CupRound
  week: number
  matches: Match[]
}

export interface AuthResponse {
  token: string
  email: string
  expiresAt: string
}

export interface CompetitionSummary {
  id: string
  name: string
  country: string | null
  kind: CompetitionKind
  teamCount: number
  currentWeek: number
  totalWeeks: number
  currentRound: CupRound | null
  winnerTeamId: string | null
  winnerTeamName: string | null
  isFinished: boolean
  /** For a league, the tier it is: 1 for the top flight. */
  division: number
  /** For a league, what each end of its table leads to; absent for a cup. */
  zones?: LeagueZones | null
}

export interface SeasonSettingsRequest {
  decisiveMoments?: boolean
  momentSounds?: boolean
}

/** How many places at each end of a league table lead somewhere; zero where none. */
export interface LeagueZones {
  championsLeague: number
  europaLeague: number
  conferenceLeague: number
  promotion: number
  relegation: number
  /** Places after the outright promotion ones that play off for the next. */
  playoff: number
}

export interface SeasonSummary {
  id: string
  name: string
  gameMode: GameMode
  userTeamId: string | null
  userTeamName: string | null
  isFinished: boolean
  createdAt: string
  competitions: CompetitionSummary[]
  /** The club that dismissed the manager, until he takes another job. */
  sackedBy?: string | null
  /** Whether the manager plays the decisive moments of his live matches. */
  decisiveMoments?: boolean
  /** Whether those moments make sound. */
  momentSounds?: boolean
}

/** Mirrors Simulation/Moments.cs. Not stored. */
export const MomentKind = { Shot: 0, Penalty: 1, PenaltyAgainst: 2, ShootoutKick: 3, ShootoutSave: 4 } as const
export type MomentKind = (typeof MomentKind)[keyof typeof MomentKind]

/** Mirrors Simulation/Moments.cs: where a keeper dives and a taker aims. Not stored. */
export const DiveZone = { TopLeft: 0, BottomLeft: 1, Middle: 2, TopRight: 3, BottomRight: 4 } as const
export type DiveZone = (typeof DiveZone)[keyof typeof DiveZone]

/** A decisive moment as the page draws it while it waits for the manager. */
export interface MomentView {
  id: string
  kind: MomentKind
  minute: number
  shooterId: string
  shooterName: string
  shooterNumber: number
  keeperId?: string | null
  keeperName?: string | null
  /** The engine's chance of a goal, 0–1, before his answer. */
  chance: number
  /** Where the power bar's sweet spot sits, 0–1. */
  powerTarget: number
  /** Half the sweet spot's width. */
  powerZone: number
  secondsToAnswer: number
}

/** How a moment came out. Ball coordinates: x from -1 (left post) to 1, y from 0 (ground) to 1 (bar). */
export interface MomentResult {
  id: string
  kind: MomentKind
  outcome: ShotOutcome
  ballX: number
  ballY: number
  keeperDive: DiveZone
  answered: boolean
  shooterId: string
  shooterName: string
}

export interface MomentAnswerRequest {
  aimX?: number | null
  aimY?: number | null
  power?: number | null
  dive?: DiveZone | null
}

export interface ShootoutKick {
  round: number
  teamId: string
  playerId: string
  playerName: string
  outcome: ShotOutcome
}

export interface ShootoutTaker {
  playerId: string
  name: string
  shirtNumber: number
  role: PlayerRole
  shooting: number
}

export interface Shootout {
  homeScore: number
  awayScore: number
  kicks: ShootoutKick[]
  /** The manager's order of takers as it stands. */
  order: ShootoutTaker[]
  choosingOrder: boolean
  orderSecondsLeft?: number | null
  over: boolean
  winnerId?: string | null
}

export interface Player {
  id: string
  name: string
  position: Position
  /** The role this player is best at; away from it they play below their rating. */
  role: PlayerRole
  shirtNumber: number
  age: number
  nationality: string
  pace: number
  shooting: number
  passing: number
  dribbling: number
  defending: number
  physical: number

  // Goalkeeping; zero for an outfield player.
  diving: number
  handling: number
  kicking: number
  reflexes: number
  speed: number
  positioning: number

  overall: number
  isStarter: boolean
  /** Where a starter stands in the shape, counted across each line from the left. */
  lineupSlot: number
  /** Where the manager placed a starter, as a percentage from the left touchline; null if never placed. */
  pitchX: number | null
  /** How far up the pitch a placed starter stands, as a percentage from their own goal line. */
  pitchY: number | null
  /** The job the spot a starter was placed on asks of them. */
  lineupRole: PlayerRole | null
  /** Fitness carried between matches, 0-100. */
  condition: number
  matchesInjured: number
  matchesSuspended: number
  yellowCards: number
  /** False while injured or suspended; such a player cannot be picked. */
  isAvailable: boolean
  /** Recent form on the 1–10 scale of a match rating; 6.5 is neutral. */
  form: number
  /** How the player feels, 0–100; 65 is content. */
  morale: number
  /** Weekly wage in euros. */
  wage: number
  /** Seasons left on his contract, counting this one. */
  contractYears: number
  /** The club that owns him, while he plays here on loan. */
  loanedFromTeamId?: string | null
  /** Matches he has played a part in this season. */
  seasonAppearances?: number
  /** True when the ratings are the manager's estimate, not a scout's report. */
  isEstimate?: boolean
  /** He has asked his club to sell him. */
  transferRequested?: boolean
  /** The manager has told him he will play in the next match. */
  playingTimePromised?: boolean
  /** A promise to him was broken this season, so he believes no other. */
  promiseBroken?: boolean
  /** How far his rating moved last summer; null before his first summer in the save. */
  ratingChange?: number | null
  /** What he is out with; None once fit. */
  injury: InjuryKind
}

/** What a player is out with. Mirrors `Domain/Enums/InjuryKind.cs`. */
export const InjuryKind = { None: 0, Knock: 1, Muscle: 2, Ligament: 3, Fracture: 4 } as const
export type InjuryKind = (typeof InjuryKind)[keyof typeof InjuryKind]

export interface Team {
  id: string
  name: string
  country: string
  logoUrl: string | null
  /** The shape the manager has chosen, as "4-4-2". */
  formation: string
  attackRating: number
  defenseRating: number
  teamOverall: number
  players: Player[]
  instructions: TeamInstructions
  /** The tier of the country's pyramid the club plays in: 1 for the top flight. */
  division: number
  /** How hard the club trains between matches. */
  training: InstructionLevel
  /** Named set-piece takers; null leaves it to the best man on the pitch. */
  cornerTakerId?: string | null
  freeKickTakerId?: string | null
  penaltyTakerId?: string | null
  /** The captain: the man named, or the natural leader while none is. */
  captainId?: string | null
}

/** Mirrors the backend's InstructionLevel. */
export const InstructionLevel = { Low: 0, Normal: 1, High: 2 } as const
export type InstructionLevel = (typeof InstructionLevel)[keyof typeof InstructionLevel]

/** The manager's five standing instructions. */
export interface TeamInstructions {
  pressing: InstructionLevel
  tempo: InstructionLevel
  width: InstructionLevel
  defensiveLine: InstructionLevel
  directness: InstructionLevel
}

/** What each instruction is called and what its three levels mean, Low to High. */
export const INSTRUCTIONS: {
  key: keyof TeamInstructions
  label: string
  levels: [string, string, string]
  hint: string
}[] = [
  {
    key: 'pressing',
    label: 'Presinq',
    levels: ['Aşağı', 'Orta', 'Yüksək'],
    hint: 'Yüksək presinq topu tez geri qaytarır, amma oyunçuları yorur və fol artırır.',
  },
  {
    key: 'tempo',
    label: 'Temp',
    levels: ['Yavaş', 'Normal', 'Sürətli'],
    hint: 'Sürətli temp daha çox hücum, amma daha pis fürsət verir və yorur.',
  },
  {
    key: 'width',
    label: 'Oyunun eni',
    levels: ['Dar', 'Normal', 'Geniş'],
    hint: 'Geniş oyun hücumu cinahlara və ötürmələrə, dar oyun mərkəzə aparır.',
  },
  {
    key: 'defensiveLine',
    label: 'Müdafiə xətti',
    levels: ['Dərin', 'Normal', 'Yüksək'],
    hint: 'Yüksək xətt topu rəqib yarısında saxlayır, amma sürətli hücumçuya qarşı açıqdır.',
  },
  {
    key: 'directness',
    label: 'Ötürmə',
    levels: ['Qısa', 'Qarışıq', 'Birbaşa'],
    hint: 'Birbaşa oyun hücumu sürətləndirir, amma topu itirir və fürsətləri natəmiz edir.',
  },
]

export interface MatchEvent {
  minute: number
  eventType: MatchEventType
  teamId: string
  description: string
  playerId: string | null
  assistPlayerId: string | null
}

export interface Match {
  id: string
  competitionId: string
  competitionName: string
  kind: CompetitionKind
  weekNumber: number
  groupName: string | null
  round: CupRound | null
  leg: number | null
  tieId: string | null
  homePenalties: number | null
  awayPenalties: number | null
  homeTeamId: string
  homeTeamName: string
  homeTeamLogoUrl: string | null
  awayTeamId: string
  awayTeamName: string
  awayTeamLogoUrl: string | null
  homeGoals: number
  awayGoals: number
  isPlayed: boolean
  isUserMatch: boolean
  events: MatchEvent[]
  /** Day of the season week: European nights are 2–4, the league round is 6. */
  day: number
}

export interface StandingsRow {
  rank: number
  teamId: string
  teamName: string
  logoUrl: string | null
  played: number
  won: number
  drawn: number
  lost: number
  goalsFor: number
  goalsAgainst: number
  goalDifference: number
  points: number
  /** The last five results in this competition, oldest first: W, D or L. */
  form?: string
}

export interface SimulateWeekResult {
  competitionId: string
  weekNumber: number
  simulatedMatches: Match[]
  pendingUserMatch: Match | null
  nextWeek: number
  competitionFinished: boolean
}

export interface LiveEvent {
  minute: number
  eventType: MatchEventType
  teamId: string
  description: string
  playerId: string | null
  assistPlayerId: string | null
}

/** A player as they stand in the running match, not as the squad stores them. */
export interface LivePlayer {
  id: string
  name: string
  position: Position
  /** The role this player belongs in. */
  role: PlayerRole
  /** The role being filled tonight, which may not be their own. */
  playedRole: PlayerRole
  shirtNumber: number
  /** Tonight's rating, already reduced if the role is not theirs. */
  overall: number
  /** Remaining stamina, 0-100, which falls as the match runs. */
  stamina: number
  onPitch: boolean
  sentOff: boolean
  injured: boolean
  yellowCards: number
  /** Taken off; he cannot come back on. */
  subbedOff: boolean
  /** Recent form on the 1–10 scale of a match rating; 6.5 is neutral. */
  form: number
  /** How the player feels, 0–100; 65 is content. */
  morale: number
}

/** One side's numbers for a match, live or played. */
export interface TeamStatLine {
  teamId: string
  /** Share of the ball, 0–100. */
  possession: number
  shots: number
  shotsOnTarget: number
  shotsBlocked: number
  /** Expected goals: the summed chance of every shot going in. */
  xg: number
  corners: number
  setPieceGoals: number
  freeKicks: number
  penalties: number
  fouls: number
  yellowCards: number
  redCards: number
  saves: number
  /** Attacks down the left, through the middle and down the right. */
  attacksByLane: [number, number, number]
  substitutions: number
}

export const Lane = { Left: 0, Centre: 1, Right: 2 } as const
export type Lane = (typeof Lane)[keyof typeof Lane]

export const LANE_LABELS: Record<Lane, string> = {
  [Lane.Left]: 'Sol cinah',
  [Lane.Centre]: 'Mərkəz',
  [Lane.Right]: 'Sağ cinah',
}

/**
 * One channel as it stands: the chance, in per cent, that an attack by each
 * side down it beats the other's cover. Each side's channel is its own, so
 * the home side's left meets the away side's right.
 */
export interface LaneDuel {
  lane: Lane
  homeChance: number
  awayChance: number
}

export interface LiveState {
  matchId: string
  seasonId: string
  competitionId: string
  minute: number
  status: LiveMatchStatus
  homeTeamId: string
  homeTeamName: string
  homeGoals: number
  awayTeamId: string
  awayTeamName: string
  awayGoals: number
  userStyle: TacticalStyle
  userFormation: string
  substitutionsUsed: number
  substitutionsRemaining: number
  speedMultiplier: number
  /** The managed side as it stands right now, for the bench sheet. */
  squad: LivePlayer[]
  events: LiveEvent[]
  homeStats: TeamStatLine
  awayStats: TeamStatLine
  lanes: LaneDuel[]
  /** The eleven on the pitch for each side, for drawing them. */
  homePitch: PitchPlayer[]
  awayPitch: PitchPlayer[]
  /** The attacking moves of the minute just played, step by step. */
  moments: PlayMoment[]
  /** The managed side's instructions as they stand in this match. */
  userInstructions: TeamInstructions
  /** The tones on offer while the match stands at half-time; empty otherwise. */
  talkOptions?: TalkOption[]
  /** The talk given at half-time, once it has been. */
  halfTimeTalk?: TalkTone | null
  /** What it did for the second half, in per cent. */
  halfTimeTalkPercent?: number | null
  homeTeamLogoUrl?: string | null
  awayTeamLogoUrl?: string | null
  /** The decisive moment waiting for the manager, while the match stands at one. */
  moment?: MomentView | null
  /** Seconds he has left to play it; still while the match is paused. */
  momentSecondsLeft?: number | null
  /** How the last moment came out, for the page to play back. */
  lastMoment?: MomentResult | null
  momentsOn?: boolean
  momentsTaken?: number
  momentsScored?: number
  momentsFaced?: number
  momentsSaved?: number
  /** The shoot-out, once a level tie has gone to one. */
  shootout?: Shootout | null
}

/** A match as the live page first sees it: the save it belongs to, who plays, whether it is over. */
export interface MatchHeader {
  seasonId: string
  match: Match
}

/** Mirrors Simulation/HalfTimeTalk.cs. Not stored. */
export const TalkTone = { Calm: 0, Encourage: 1, Demand: 2 } as const
export type TalkTone = (typeof TalkTone)[keyof typeof TalkTone]

export interface TalkOption {
  tone: TalkTone
  label: string
  hint: string
}

/** A player on the pitch as the live view draws him. */
export interface PitchPlayer {
  id: string
  name: string
  shirtNumber: number
  playedRole: PlayerRole
}

/** Mirrors the backend's PlayStepKind. */
export const PlayStepKind = {
  Tackle: 0,
  Foul: 1,
  YellowCard: 2,
  RedCard: 3,
  Injury: 4,
  Cross: 5,
  Corner: 6,
  FreeKick: 7,
  Penalty: 8,
  Shot: 9,
  Cleared: 10,
  OwnGoal: 11,
} as const
export type PlayStepKind = (typeof PlayStepKind)[keyof typeof PlayStepKind]

/** Mirrors the backend's ShotKind. */
export const ShotKind = { OpenPlay: 0, Header: 1, FreeKick: 2, Penalty: 3 } as const
export type ShotKind = (typeof ShotKind)[keyof typeof ShotKind]

/** Mirrors the backend's ShotOutcome. */
export const ShotOutcome = { Goal: 0, Saved: 1, Wide: 2, Blocked: 3 } as const
export type ShotOutcome = (typeof ShotOutcome)[keyof typeof ShotOutcome]

/** One step of an attacking move, as the engine played it. */
export interface PlayStep {
  kind: PlayStepKind
  /** Who does it: the tackler, the offender, the crosser, the taker, the shooter. */
  playerId?: string | null
  /** The team-mate who set a shot up. */
  partnerId?: string | null
  /** The other side's man in it: the keeper, the blocker, the offender for a penalty. */
  opponentId?: string | null
  shot?: ShotKind | null
  xg?: number | null
  outcome?: ShotOutcome | null
}

/** One attacking move: who had the ball, down which channel, and what followed. */
export interface PlayMoment {
  minute: number
  teamId: string
  lane: Lane
  steps: PlayStep[]
}

/** One player's line on a match page. */
export interface PlayerMatchRow {
  playerId: string
  name: string
  shirtNumber: number
  role: PlayerRole
  position: Position
  started: boolean
  minutes: number
  /** 3.0–10.0, or null for under ten minutes on the pitch. */
  rating: number | null
  goals: number
  assists: number
  shots: number
  shotsOnTarget: number
  xg: number
  keyPasses: number
  tackles: number
  blocks: number
  saves: number
  yellowCards: number
  redCards: number
  ownGoals: number
}

/** A played match in full. Statistics are null for matches from before they were kept. */
export interface MatchDetail {
  match: Match
  homeStats: TeamStatLine | null
  awayStats: TeamStatLine | null
  homePlayers: PlayerMatchRow[]
  awayPlayers: PlayerMatchRow[]
  playerOfTheMatchId: string | null
  /** The manager's decisive moments in it, when he played it live with them on. */
  moments?: MomentTally | null
}

/** How the manager did in one match's decisive moments. A shoot-out's kicks count. */
export interface MomentTally {
  teamId: string
  taken: number
  scored: number
  faced: number
  saved: number
}

export interface MomentMatch {
  matchId: string
  week: number
  opponent: string
  home: boolean
  taken: number
  scored: number
  faced: number
  saved: number
}

/** The manager's decisive moments over a season. */
export interface MomentRecord {
  matches: number
  taken: number
  scored: number
  faced: number
  saved: number
  scoredShare: number | null
  savedShare: number | null
  byMatch: MomentMatch[]
}

export interface CreateSeasonRequest {
  name: string
  gameMode: GameMode
  userTeamId: string | null
}

export interface StartLiveRequest {
  style: TacticalStyle
  formation: string
  speedMultiplier: number
  /** Whether this match stops for decisive moments; the save's setting when left out. */
  decisiveMoments?: boolean | null
}

export interface TacticsUpdateRequest {
  style?: TacticalStyle | null
  formation?: string | null
  substitution?: { playerOutId: string; playerInId: string } | null
  instructions?: TeamInstructions | null
}

export interface PlayerStatRow {
  rank: number
  playerId: string
  playerName: string
  position: Position
  teamId: string
  teamName: string
  goals: number
  assists: number
  yellowCards: number
  redCards: number
  matchesPlayed: number
  /** Average match rating, on the rating chart only. */
  averageRating?: number | null
}

/** A club's expected goals for and against beside its real ones. */
export interface TeamXgRow {
  teamId: string
  teamName: string
  matches: number
  xg: number
  xgAgainst: number
  goals: number
  goalsAgainst: number
}

export interface TeamFormRow {
  teamId: string
  teamName: string
  /** Most recent result first: "W", "D" or "L". */
  form: string[]
  goalsFor: number
  goalsAgainst: number
  pointsFromForm: number
}

export interface LeagueStatistics {
  topScorers: PlayerStatRow[]
  topAssists: PlayerStatRow[]
  mostBooked: PlayerStatRow[]
  form: TeamFormRow[]
  matchesPlayed: number
  totalGoals: number
  goalsPerMatch: number
  cleanSheets: number
  biggestWin: string | null
  topRated: PlayerStatRow[]
  teamXg: TeamXgRow[]
}

export interface GroupRow {
  rank: number
  teamId: string
  teamName: string
  logoUrl: string | null
  played: number
  won: number
  drawn: number
  lost: number
  goalsFor: number
  goalsAgainst: number
  goalDifference: number
  points: number
  qualified: boolean
}

export interface CupGroup {
  name: string
  table: GroupRow[]
}

export interface CupTie {
  tieId: string
  round: CupRound
  homeTeamId: string
  homeTeamName: string
  homeTeamLogoUrl: string | null
  awayTeamId: string
  awayTeamName: string
  awayTeamLogoUrl: string | null
  homeAggregate: number
  awayAggregate: number
  isComplete: boolean
  winnerTeamId: string | null
  decidedOnPenalties: boolean
  legs: Match[]
}

export interface CupBracket {
  competitionId: string
  name: string
  started: boolean
  finished: boolean
  currentRound: CupRound | null
  winnerTeamId: string | null
  winnerTeamName: string | null
  groups: CupGroup[]
  ties: CupTie[]
}

export interface CupRoundResult {
  round: CupRound
  simulatedMatches: Match[]
  pendingUserMatch: Match | null
  nextRound: CupRound | null
  cupFinished: boolean
  winnerTeamId: string | null
  winnerTeamName: string | null
}

export interface HeadToHeadMatch {
  matchId: string
  weekNumber: number
  homeTeamName: string
  homeGoals: number
  awayGoals: number
  awayTeamName: string
}

export interface HeadToHeadSummary {
  teamAId: string
  teamAName: string
  teamBId: string
  teamBName: string
  teamAWins: number
  draws: number
  teamBWins: number
  teamAGoals: number
  teamBGoals: number
  matches: HeadToHeadMatch[]
}

/** One starter and the spot they were placed on; the spot decides their job. */
export interface LineupSpot {
  playerId: string
  x: number
  y: number
}

export interface SetLineupRequest {
  /** The preset shape the manager last picked, which the spots were laid out from. */
  formation: string
  starters: LineupSpot[]
}

/** When the market is open. Mirrors the backend's TransferWindow. */
export const TransferWindow = { Closed: 0, Summer: 1, Winter: 2 } as const
export type TransferWindow = (typeof TransferWindow)[keyof typeof TransferWindow]

/** Where a bid has got to. */
export const OfferStatus = {
  Pending: 0,
  Accepted: 1,
  Rejected: 2,
  Withdrawn: 3,
  Expired: 4,
} as const
export type OfferStatus = (typeof OfferStatus)[keyof typeof OfferStatus]

export interface TransferWindowState {
  window: TransferWindow
  isOpen: boolean
  currentWeek: number
  /** Last week of the window now open; null while it is shut. */
  closesAfterWeek: number | null
  /** Week the market next opens; null once winter has passed. */
  opensAtWeek: number | null
  /** What the managed club has left to spend. */
  budget: number
}

/** A player as the market lists him. */
export interface MarketPlayer {
  id: string
  name: string
  position: Position
  role: PlayerRole
  age: number
  nationality: string
  overall: number
  pace: number
  shooting: number
  passing: number
  dribbling: number
  defending: number
  physical: number
  teamId: string
  teamName: string
  teamLogoUrl: string | null
  /** What he is worth; a club will usually want more than this. */
  value: number
  hasPendingOffer: boolean
  /** Why he cannot be bought right now, or null if he can. */
  unavailable: string | null
  /** The weekly wage he would be paid at the manager's club. */
  wageAtYourClub: number
  /** Why he cannot be asked for on loan, or null if he can. */
  loanBlock?: string | null
  /** True when the ratings shown are an estimate, not a scout's report. */
  isEstimate?: boolean
  /** The week a scout's report on him is due, while it is on its way. */
  scoutDueWeek?: number | null
  /** True when he is on the manager's watch list. */
  isShortlisted?: boolean
}

/** A scout's report, done or on its way. */
export interface ScoutReport {
  playerId: string
  playerName: string
  isReady: boolean
  dueWeek: number | null
  /** His real rating, once the report is in. */
  overall: number | null
  teamName: string | null
}

export interface Scouting {
  reports: ScoutReport[]
  pending: number
  maxPending: number
  cost: number
}

/** A player on loan, as the manager's club sees him. */
export interface Loan {
  playerId: string
  name: string
  position: Position
  age: number
  overall: number
  /** The club he plays for if lent out, the club that owns him if borrowed. */
  otherClub: string
  appearances: number
}

export interface Loans {
  lent: Loan[]
  borrowed: Loan[]
}

/** What became of a loan the manager asked for. */
export interface LoanResult {
  agreed: boolean
  message: string
}

export interface TransferOffer {
  id: string
  playerId: string
  playerName: string
  playerPosition: Position
  playerOverall: number
  playerAge: number
  playerValue: number
  fromTeamId: string
  fromTeamName: string
  toTeamId: string
  toTeamName: string
  amount: number
  status: OfferStatus
  weekMade: number
  responseReason: string | null
  /** True when the managed club is the one being asked to sell. */
  isIncoming: boolean
}

export interface CompletedTransfer {
  id: string
  playerId: string
  playerName: string
  fromTeamName: string
  toTeamName: string
  amount: number
  week: number
  window: TransferWindow
  completedAt: string
  /** Which year of the save; a move with no fee is a player whose contract ran out. */
  year?: number
  /** A season's loan: no fee, and he goes back in the summer. */
  isLoan?: boolean
}

export interface MakeOfferRequest {
  playerId: string
  amount: number
}

/** Filters for the market list; every one of them optional. */
export interface MarketQuery {
  position?: Position
  minOverall?: number
  maxAge?: number
  maxPrice?: number
  search?: string
  take?: number
  /** Only the players on the manager's watch list. */
  shortlisted?: boolean
}

/** How one competition finished in one year of a career. */
export interface SeasonRecord {
  year: number
  competitionName: string
  country: string | null
  championTeamId: string | null
  championTeamName: string | null
  /** Where the managed club finished, if it played in this league. */
  userRank: number | null
  userPoints: number | null
  userBudget: number | null
  /** True when the manager's own club won it. */
  userWon: boolean
  kind: CompetitionKind
  /** Who scored most in it; own goals do not count. Null in years before it was kept. */
  topScorerName: string | null
  topScorerTeamName: string | null
  topScorerGoals: number | null
  /** The league's player of the season, by average match rating; null for cups. */
  playerOfSeasonName: string | null
  playerOfSeasonTeamName: string | null
  playerOfSeasonRating: number | null
  /** The same award among those 21 or younger. */
  youngPlayerName: string | null
  youngPlayerTeamName: string | null
  youngPlayerRating: number | null
  /** The league's team of the season, goalkeeper first; null for cups and older years. */
  teamOfSeason?: TeamOfSeasonPlayer[] | null
}

/** One of a season's eleven: who, for whom, in which line, and his average rating. */
export interface TeamOfSeasonPlayer {
  name: string
  teamName: string
  position: Position
  rating: number
}

/** Every year of one competition, newest first. */
export interface CompetitionHistory {
  name: string
  kind: CompetitionKind
  country: string | null
  years: SeasonRecord[]
}

/** The record books of a save: every league and cup it has finished. */
export interface History {
  competitions: CompetitionHistory[]
}

/** A player whose career ended, and the youngster who took his place. */
export interface Retirement {
  name: string
  age: number
  overall: number
  teamName: string
  replacedBy: string | null
}

/** A player whose rating moved over the summer. */
export interface Development {
  name: string
  age: number
  before: number
  after: number
  teamName: string
}

/** What a year did, shown when the next one begins. */
export interface SeasonRollover {
  /** The year just closed. */
  year: number
  /** The year now beginning. */
  nextYear: number
  records: SeasonRecord[]
  retired: Retirement[]
  improved: Development[]
  declined: Development[]
  /** The manager's players whose contracts ran out, and where they went. */
  released?: Released[] | null
  /** The board's verdict on the year; null outside Manager Mode. */
  board?: BoardVerdict | null
  /** The manager's year at a glance; null when he had no club. */
  review?: YearReview | null
}

/** One of the club's matches of the year, from its side. */
export interface YearResult {
  matchId: string
  competitionName: string
  week: number
  opponentName: string
  home: boolean
  goalsFor: number
  goalsAgainst: number
}

/** A player of the manager's club over the year. */
export interface YearStar {
  playerId: string
  name: string
  appearances: number
  averageRating: number | null
  goals: number
  assists: number
}

/** The manager's year: record, best and worst results, his best players and milestones. */
export interface YearReview {
  clubName: string
  played: number
  won: number
  drawn: number
  lost: number
  goalsFor: number
  goalsAgainst: number
  bestWin: YearResult | null
  worstDefeat: YearResult | null
  playerOfTheYear: YearStar | null
  topScorer: YearStar | null
  achievements: Achievement[]
}

/** A player who left the manager's club when his contract ended. */
export interface Released {
  name: string
  age: number
  overall: number
  toTeamName: string | null
}

/** What the board asks of the manager. Mirrors the backend's BoardGoal. */
export const BoardGoal = { None: 0, Title: 1, TopFour: 2, TopHalf: 3, Survive: 4, Promotion: 5 } as const
export type BoardGoal = (typeof BoardGoal)[keyof typeof BoardGoal]

/** What the board made of the year, and the goal it sets for the next. */
export interface BoardVerdict {
  goal: BoardGoal
  targetRank: number
  finishedRank: number | null
  met: boolean
  confidence: number
  dismissed: boolean
  clubName: string
  nextGoal: BoardGoal
  nextTargetRank: number
}

/** A week of the club's money. */
export interface ClubFinances {
  budget: number
  /** The part of the income paid every week; the rest is taken at the gate. */
  weeklyIncome: number
  wageBill: number
  /** Weekly income less wages: what the budget moves by each week, before the gate and prize money. */
  weeklyNet: number
  /** What the club's home matches have taken at the gate this season. */
  gateThisSeason: number
  homeMatchesPaid: number
  lastGate: number | null
  lastGateOpponent: string | null
  stadium?: Stadium | null
  /** The season being played, by where the money came from and went. */
  thisSeason?: Ledger | null
  /** The season before, closed at rollover; null in a save's first season. */
  lastSeason?: Ledger | null
  /** The backroom: fitness coach, physio and youth coach. */
  staff?: StaffPost[] | null
  /** What the backroom costs a week above ordinary staff. */
  staffBill?: number
  /** The shirt sponsor: the deal signed, or the offers while they are open. */
  sponsor?: Sponsor | null
  /** The budget at the end of each week of the year so far, oldest first. */
  budgetHistory?: BudgetPoint[] | null
}

/** Mirrors Domain/Enums/SponsorDeal.cs. Stored, so append-only. */
export const SponsorDeal = { None: 0, Fixed: 1, PerWin: 2, Finish: 3 } as const
export type SponsorDeal = (typeof SponsorDeal)[keyof typeof SponsorDeal]

export interface SponsorOffer {
  deal: SponsorDeal
  title: string
  signingFee: number
  description: string
}

/** The season's sponsor deal, what it has paid so far, and the offers while still open. */
export interface Sponsor {
  deal: SponsorDeal
  title: string
  isOpen: boolean
  /** The season week the offers close at; then an unsigned club takes the sure sum. */
  deadline: number
  earnedThisSeason: number
  offers: SponsorOffer[]
}

/** Mirrors Finances/ClubStaff.cs. Not stored as a kind. */
export const StaffRole = { Fitness: 0, Medical: 1, Youth: 2 } as const
export type StaffRole = (typeof StaffRole)[keyof typeof StaffRole]

export interface StaffLevel {
  level: number
  name: string
  weeklyCost: number
  effect: string
  /** Paid at once on taking this level now: a youth coach's pay for the weeks already gone. */
  upFront?: number
}

/** One backroom post: who holds it now, and what each level would cost and do. */
export interface StaffPost {
  role: StaffRole
  title: string
  level: number
  levels: StaffLevel[]
}

/** A club's records in this save; the season being played counts as soon as it beats one. */
export interface ClubRecords {
  biggestWin: MatchRecord | null
  heaviestDefeat: MatchRecord | null
  topScorer: ScorerRecord | null
  recordSigning: TransferRecord | null
  recordSale: TransferRecord | null
}

export interface MatchRecord {
  goalsFor: number
  goalsAgainst: number
  opponent: string
  year: number
}

/** Goals in one season for the club, every competition. */
export interface ScorerRecord {
  name: string
  goals: number
  year: number
}

/** A fee, with the club on the other side of it. */
export interface TransferRecord {
  playerName: string
  otherClub: string
  fee: number
  year: number
}

/** A season of a club's money: what came in and went out, by kind. */
export interface Ledger {
  income: number
  gate: number
  prizes: number
  sales: number
  boardGrants: number
  sponsor: number
  wages: number
  purchases: number
  building: number
  scouting: number
  staff: number
  totalIn: number
  totalOut: number
  balance: number
}

/** The ground: what has been built, and what the next stand would cost and bring. */
export interface Stadium {
  stands: number
  maxStands: number
  /** How much bigger the ground is than the one the club started with, in percent. */
  extraCapacityPercent: number
  /** Weeks until the stand being built opens; 0 when nothing is being built. */
  weeksLeft: number
  /** The next stand's price; null once the ground is at its largest. */
  nextCost: number | null
  /** What the next stand adds to a season of home league gates at an ordinary crowd. */
  seasonGain: number
  /** Why a stand cannot be started now, or null. */
  blocked: string | null
}

/** What the board asks and how it feels about the manager. */
export interface BoardState {
  goal: BoardGoal
  targetRank: number
  confidence: number
  currentRank: number | null
  leagueSize: number
  sackedBy: string | null
  /** Why he cannot ask the board for transfer money now, or null if he can. */
  budgetAskBlocked?: string | null
}

/** The board's answer to a request for transfer money, and the office as it now stands. */
export interface BudgetAnswer {
  granted: boolean
  amount: number
  confidenceChange: number
  message: string
  office: ClubOffice
}

/** One match a player played this season, from his side's point of view. */
export interface PlayerSeasonMatch {
  matchId: string
  week: number
  competition: string
  teamId: string
  teamName: string
  opponent: string
  atHome: boolean
  goalsFor: number
  goalsAgainst: number
  started: boolean
  minutes: number
  goals: number
  assists: number
  shots: number
  xg: number
  rating: number | null
  yellowCards: number
  redCards: number
  playerOfTheMatch: boolean
}

/** A player's season added up. */
export interface PlayerSeasonTotals {
  appearances: number
  starts: number
  minutes: number
  goals: number
  assists: number
  shots: number
  xg: number
  averageRating: number | null
  yellowCards: number
  redCards: number
  playerOfTheMatch: number
  cleanSheets: number
}

/** A player's season so far: who he is, every match he played and the totals. */
export interface PlayerSeason {
  playerId: string
  name: string
  position: Position
  age: number
  nationality: string
  shirtNumber: number
  teamId: string
  teamName: string
  teamLogoUrl: string | null
  totals: PlayerSeasonTotals
  matches: PlayerSeasonMatch[]
  /** Closed seasons, latest first; a year at two clubs has a line for each. */
  history: PlayerPastSeason[]
}

/** One closed season of a player's at one club. */
export interface PlayerPastSeason {
  year: number
  teamName: string
  appearances: number
  starts: number
  minutes: number
  goals: number
  assists: number
  averageRating: number | null
  yellowCards: number
  redCards: number
  playerOfTheMatch: number
  cleanSheets: number
}

/** What the manager may say to the press after a match. Mirrors `PressAnswer`. */
export const PressAnswer = {
  Praise: 0,
  Criticise: 1,
  BlameReferee: 2,
} as const
export type PressAnswer = (typeof PressAnswer)[keyof typeof PressAnswer]

/** One answer the manager may give the press, and what it will do. */
export interface PressOption {
  answer: PressAnswer
  label: string
  hint: string
}

/** The press conference after the manager's latest match, or why there is none. */
export interface PressConference {
  available: boolean
  reason: string | null
  matchId: string | null
  opponent: string | null
  atHome: boolean | null
  goalsFor: number | null
  goalsAgainst: number | null
  competition: string | null
  options: PressOption[]
}

/** What came of the manager's answer. */
export interface PressResult {
  message: string
  playersLifted: number
  playersHurt: number
  confidenceChange: number
}

/** The club's budget at the end of one week. */
export interface BudgetPoint {
  week: number
  budget: number
}

/** One player's contract, and what he would ask to stay. */
export interface Contract {
  playerId: string
  name: string
  position: Position
  age: number
  overall: number
  morale: number
  wage: number
  contractYears: number
  demand: number
  willTalk: boolean
  /** The longest new contract he will sign, in seasons after this one. */
  maxYears: number
  /** He has asked to leave, which is why he will not talk. */
  transferRequested?: boolean
}

/** The manager's office: the books, the board and the contracts. */
export interface ClubOffice {
  teamId: string | null
  teamName: string | null
  finances: ClubFinances | null
  board: BoardState
  contracts: Contract[]
  /** This summer's boys from the academy, waiting to be signed or let go. */
  academy?: Prospect[] | null
}

/** A boy the academy sent up this summer. */
export interface Prospect {
  id: string
  name: string
  position: Position
  role: PlayerRole
  age: number
  nationality: string
  overall: number
  /** The weekly wage he would sign for. */
  wage: number
  pace: number
  shooting: number
  passing: number
  dribbling: number
  defending: number
  physical: number
}

/** A manager's record across every season played. */
export interface Career {
  currentYear: number
  /** True once every competition is finished and the year can be closed. */
  canAdvance: boolean
  userTeamName: string | null
  titlesWon: number
  /** The league years only, newest first. */
  history: SeasonRecord[]
  /** Everything the managed club has won, leagues and cups, newest first. */
  honours: SeasonRecord[] | null
  /** The manager's standing, on the clubs' scale (an eleven's average rating); 0 before his first club. */
  reputation: number
  /** Clubs offering him a job, the closest to his standing first. */
  jobOffers: JobOffer[] | null
  /** His spells at his clubs, first first, the current one counted to date. */
  spells?: ManagerSpell[] | null
  /** Every achievement, earned or not, in the order of the list. */
  achievements?: Achievement[] | null
}

/** One milestone of the manager's career, with the year it was earned, if it has been. */
export interface Achievement {
  kind: string
  title: string
  description: string
  year: number | null
}

/** A spell at one club: the years it covered and its results in every competition. */
export interface ManagerSpell {
  teamName: string
  fromYear: number
  toYear: number | null
  played: number
  won: number
  drawn: number
  lost: number
  goalsFor: number
  goalsAgainst: number
}

/** A club that wants the manager. */
export interface JobOffer {
  teamId: string
  teamName: string
  logoUrl: string | null
  country: string
  division: number
  /** The average rating of its eleven. */
  strength: number
}

/** A club the search turned up. */
export interface TeamHit {
  id: string
  name: string
  country: string
  logoUrl: string | null
  teamOverall: number
}

/** A player the search turned up, with the club he plays for. */
export interface PlayerHit {
  id: string
  name: string
  position: Position
  role: PlayerRole
  age: number
  overall: number
  teamId: string
  teamName: string
  teamLogoUrl: string | null
  /** True when he plays for the club the manager runs. */
  isMine: boolean
  /** True when the rating is an estimate, not a scout's report. */
  isEstimate?: boolean
}

export interface SearchResult {
  teams: TeamHit[]
  players: PlayerHit[]
}

export interface EuropeTableRow {
  rank: number
  teamId: string
  teamName: string
  logoUrl: string | null
  country: string
  played: number
  won: number
  drawn: number
  lost: number
  goalsFor: number
  goalsAgainst: number
  points: number
  eliminated: boolean
}

/** One European competition: its league-phase table and every match it has drawn. */
export interface EuropeOverview {
  competitionId: string
  kind: CompetitionKind
  name: string
  currentRound: CupRound | null
  winnerTeamId: string | null
  winnerName: string | null
  /** Places 1..directPlaces go straight into the bracket. */
  directPlaces: number
  /** Places up to this one play the knockout play-off; below it a club is out. */
  lastPlayoffPlace: number
  table: EuropeTableRow[]
  matches: Match[]
}

/** What a news item is about. Mirrors `Domain/Enums/NewsKind.cs`. */
export const NewsKind = {
  Injury: 0,
  Suspension: 1,
  Signing: 2,
  Sale: 3,
  BigTransfer: 4,
  Offer: 5,
  Window: 6,
  Contracts: 7,
  Board: 8,
  Dismissed: 9,
  Trophy: 10,
  SeasonReview: 11,
  Departure: 12,
  Loan: 13,
  Scouting: 14,
  Promotion: 15,
  JobOffer: 16,
  TransferRequest: 17,
  Stadium: 18,
  Promise: 19,
  Development: 20,
  TeamOfTheWeek: 21,
  Achievement: 22,
  Academy: 23,
  MidSeason: 24,
  PlayerOfTheMonth: 25,
  DecisiveMoments: 26,
} as const
export type NewsKind = (typeof NewsKind)[keyof typeof NewsKind]

/** One line of the news feed. Week 0 is the summer between two seasons. */
export interface NewsItem {
  id: string
  year: number
  week: number
  kind: NewsKind
  headline: string
  body: string | null
  aboutMyClub: boolean
  isRead: boolean
}

export interface NewsFeed {
  unread: number
  items: NewsItem[]
}

/** A player in the next opponent's expected eleven, in the job he will do. */
export interface OpponentPlayer {
  player: Player
  playedRole: PlayerRole
}

/** One of the opponent's recent results, from their side. */
export interface RecentResult {
  matchId: string
  opponentName: string
  home: boolean
  goalsFor: number
  goalsAgainst: number
  outcome: 'W' | 'D' | 'L'
}

/** The report before the managed club's next match: the opponent's plan as their manager will set it. */
export interface OpponentReport {
  matchId: string
  competitionName: string
  week: number
  day: number
  userIsHome: boolean
  teamId: string
  teamName: string
  logoUrl: string | null
  formation: string
  style: TacticalStyle
  instructions: TeamInstructions
  eleven: OpponentPlayer[]
  absent: Player[]
  recent: RecentResult[]
  scorers: { playerId: string; name: string; goals: number }[]
  meetingsWon: number
  meetingsDrawn: number
  meetingsLost: number
  notes: string[]
  /** The manager's instructions as they stand. */
  ownInstructions: TeamInstructions
}

/** The scout's suggestions for one match. */
export interface ScoutAdviceReport {
  matchId: string
  advice: ScoutAdvice[]
}

/**
 * One change the scout suggests. The figures are the scout's trial matches in
 * the engine: average goals for and against and points a match, with the
 * change and as the side stands.
 */
export interface ScoutAdvice {
  text: string
  instruction: keyof TeamInstructions
  level: InstructionLevel
  goalsFor: number
  goalsAgainst: number
  points: number
  currentGoalsFor: number
  currentGoalsAgainst: number
  currentPoints: number
}
