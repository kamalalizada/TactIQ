import { api } from './client'
import type { SetPieceTakers } from '@/components/SetPiecePicker'
import type {
  MatchHeader,
  MomentAnswerRequest,
  MomentRecord,
  SeasonSettingsRequest,
  TalkTone,
  SponsorDeal,
  StaffRole,
  ClubRecords,
  EuropeOverview,
  DomesticCup,
  AuthResponse,
  CreateSeasonRequest,
  Career,
  BudgetAnswer,
  PressAnswer,
  PressConference,
  PressResult,
  PlayerSeason,
  ClubOffice,
  NewsFeed,
  Contract,
  CompletedTransfer,
  CupBracket,
  CupRoundResult,
  HeadToHeadSummary,
  History,
  LeagueStatistics,
  LiveState,
  LoanResult,
  Loans,
  ScoutReport,
  Scouting,
  MakeOfferRequest,
  MarketPlayer,
  Player,
  MarketQuery,
  Match,
  MatchDetail,
  SearchResult,
  SeasonRollover,
  SeasonSummary,
  SetLineupRequest,
  SimulateWeekResult,
  StandingsRow,
  StartLiveRequest,
  TacticsUpdateRequest,
  InstructionLevel,
  Team,
  TeamInstructions,
  OpponentReport,
  ScoutAdviceReport,
  TransferOffer,
  TransferWindowState,
} from '@/types'

export const authApi = {
  register: (email: string, password: string) =>
    api.post<AuthResponse>('/auth/register', { email, password }),
  login: (email: string, password: string) =>
    api.post<AuthResponse>('/auth/login', { email, password }),
  /** Opens a throwaway account, so a visitor can play without registering. */
  guest: () => api.post<AuthResponse>('/auth/guest'),
}

/** A season owns the squads and holds one or more competitions. */
export const seasonApi = {
  list: () => api.get<SeasonSummary[]>('/seasons'),
  get: (seasonId: string) => api.get<SeasonSummary>(`/seasons/${seasonId}`),
  create: (request: CreateSeasonRequest) => api.post<SeasonSummary>('/seasons', request),
  remove: (seasonId: string) => api.delete<void>(`/seasons/${seasonId}`),
  /** The save's own settings: decisive moments and their sound. */
  updateSettings: (seasonId: string, request: SeasonSettingsRequest) =>
    api.patch<SeasonSummary>(`/seasons/${seasonId}/settings`, request),
  /** The manager's decisive moments this season. */
  moments: (seasonId: string) => api.get<MomentRecord>(`/seasons/${seasonId}/moments`),
  teams: (seasonId: string, country?: string) =>
    api.get<Team[]>(
      `/seasons/${seasonId}/teams${country ? `?country=${encodeURIComponent(country)}` : ''}`,
    ),
  /** Sets the managed club's formation and starting eleven. */
  setLineup: (seasonId: string, request: SetLineupRequest) =>
    api.patch<Team>(`/seasons/${seasonId}/lineup`, request),
  setInstructions: (seasonId: string, instructions: TeamInstructions) =>
    api.patch<Team>(`/seasons/${seasonId}/instructions`, instructions),
  /** How hard the managed club trains: Low, Normal or High. */
  setTraining: (seasonId: string, level: InstructionLevel) =>
    api.patch<Team>(`/seasons/${seasonId}/training`, { level }),
  setSetPieceTakers: (seasonId: string, takers: SetPieceTakers) =>
    api.patch<Team>(`/seasons/${seasonId}/set-pieces`, takers),
  /** Hands the managed club's armband to one of its players. */
  setCaptain: (seasonId: string, playerId: string) =>
    api.patch<Team>(`/seasons/${seasonId}/captain`, { playerId }),
  /** Picks the managed club; only allowed before the season kicks off. */
  setUserTeam: (seasonId: string, teamId: string) =>
    api.patch<SeasonSummary>(`/seasons/${seasonId}/user-team`, { teamId }),
  /** Finds clubs and players by name, for the header search box. */
  search: (seasonId: string, query: string) =>
    api.get<SearchResult>(
      `/seasons/${seasonId}/search?q=${encodeURIComponent(query)}`,
    ),
  /** Season-wide by default; pass a competition to narrow it to one league. */
  statistics: (seasonId: string, competitionId?: string) =>
    api.get<LeagueStatistics>(
      `/seasons/${seasonId}/statistics${competitionId ? `?competitionId=${competitionId}` : ''}`,
    ),
  /** One played match: timeline, both sides' numbers, every player's line. */
  matchDetail: (seasonId: string, matchId: string) =>
    api.get<MatchDetail>(`/seasons/${seasonId}/matches/${matchId}`),
  /** One club's matches this season in every competition, played and to come. */
  teamMatches: (seasonId: string, teamId: string) =>
    api.get<Match[]>(`/seasons/${seasonId}/teams/${teamId}/matches`),
  /** One player's season: every match he played and the totals. */
  playerSeason: (seasonId: string, playerId: string) =>
    api.get<PlayerSeason>(`/seasons/${seasonId}/players/${playerId}`),
  headToHead: (seasonId: string, teamA: string, teamB: string) =>
    api.get<HeadToHeadSummary>(
      `/seasons/${seasonId}/head-to-head?teamA=${teamA}&teamB=${teamB}`,
    ),
  /**
   * Advances every competition in the season by one week. Pass includeUserMatch
   * to settle the manager's own match rather than leaving it to be played live.
   */
  simulateWeek: (seasonId: string, includeUserMatch = false) =>
    api.post<SimulateWeekResult[]>(
      `/seasons/${seasonId}/simulate-week${includeUserMatch ? '?includeUserMatch=true' : ''}`,
    ),
}

/** Tables and fixtures belong to a competition inside a season. */
export const competitionApi = {
  standings: (competitionId: string) =>
    api.get<StandingsRow[]>(`/competitions/${competitionId}/standings`),
  fixtures: (competitionId: string, week?: number) =>
    api.get<Match[]>(`/competitions/${competitionId}/fixtures${week ? `?week=${week}` : ''}`),
  simulateWeek: (competitionId: string, includeUserMatch = false) =>
    api.post<SimulateWeekResult>(
      `/competitions/${competitionId}/simulate-week${
        includeUserMatch ? '?includeUserMatch=true' : ''
      }`,
    ),
}

/** The in-season European competitions. They are played by the season's own simulate call. */
export const clubApi = {
  /** The manager's office: the club's books, the board and the contracts. */
  get: (seasonId: string) => api.get<ClubOffice>(`/seasons/${seasonId}/club`),

  /** Offers a player a new deal running this many seasons beyond the current one. */
  renew: (seasonId: string, playerId: string, years: number) =>
    api.post<Contract>(`/seasons/${seasonId}/club/contracts/${playerId}/renew`, { years }),

  /** Starts a new stand, paid from the budget now; it opens after some weeks. */
  buildStand: (seasonId: string) => api.post<ClubOffice>(`/seasons/${seasonId}/club/stadium`),
  setStaff: (seasonId: string, role: StaffRole, level: number) =>
    api.post<ClubOffice>(`/seasons/${seasonId}/club/staff`, { role, level }),

  /** Signs one of this season's sponsor offers. */
  signSponsor: (seasonId: string, deal: SponsorDeal) =>
    api.post<ClubOffice>(`/seasons/${seasonId}/club/sponsor`, { deal }),

  /** Take an academy boy into the squad on his first contract. */
  signProspect: (seasonId: string, prospectId: string) =>
    api.post<ClubOffice>(`/seasons/${seasonId}/club/academy/${prospectId}/sign`),

  /** Let an academy boy go. */
  releaseProspect: (seasonId: string, prospectId: string) =>
    api.post<ClubOffice>(`/seasons/${seasonId}/club/academy/${prospectId}/release`),

  /** The club's records in this save. */
  records: (seasonId: string) => api.get<ClubRecords>(`/seasons/${seasonId}/club/records`),

  /** Asks the board for transfer money; once in each half of the season. */
  askForBudget: (seasonId: string) =>
    api.post<BudgetAnswer>(`/seasons/${seasonId}/club/budget-request`),

  /** Tells one of the manager's players he will play in the next match. */
  promise: (seasonId: string, playerId: string) =>
    api.post<Player>(`/seasons/${seasonId}/club/players/${playerId}/promise`),

  /** The press conference after the manager's latest match, or why there is none. */
  press: (seasonId: string) => api.get<PressConference>(`/seasons/${seasonId}/club/press`),

  /** Answers the press about the latest match; once for each match. */
  answerPress: (seasonId: string, answer: PressAnswer) =>
    api.post<PressResult>(`/seasons/${seasonId}/club/press`, { answer }),
}

export const newsApi = {
  /** The newest items of the feed, and how many are still unread. */
  get: (seasonId: string, take = 50) => api.get<NewsFeed>(`/seasons/${seasonId}/news?take=${take}`),

  /** Marks the whole feed read. */
  markRead: (seasonId: string) => api.post<void>(`/seasons/${seasonId}/news/read`),
}

export const domesticCupApi = {
  list: (seasonId: string) => api.get<DomesticCup[]>(`/seasons/${seasonId}/cups`),
}

export const europeApi = {
  overview: (seasonId: string) => api.get<EuropeOverview[]>(`/seasons/${seasonId}/europe`),
  /** The manager's matches in the coming week, every competition, in the order they are played. */
  myWeek: (seasonId: string) => api.get<Match[]>(`/seasons/${seasonId}/europe/my-week`),
}

export const cupApi = {
  bracket: (seasonId: string) => api.get<CupBracket>(`/seasons/${seasonId}/champions-league`),
  start: (seasonId: string) => api.post<CupBracket>(`/seasons/${seasonId}/champions-league/start`),
  playRound: (seasonId: string, includeUserMatch = false) =>
    api.post<CupRoundResult>(
      `/seasons/${seasonId}/champions-league/play-round${
        includeUserMatch ? '?includeUserMatch=true' : ''
      }`,
    ),
  playAll: (seasonId: string, includeUserMatch = false) =>
    api.post<CupRoundResult>(
      `/seasons/${seasonId}/champions-league/play-all${
        includeUserMatch ? '?includeUserMatch=true' : ''
      }`,
    ),
}

/** Buying and selling players during a season's transfer windows. */
export const transferApi = {
  /** Whether the market is open, and what the managed club can spend. */
  window: (seasonId: string) =>
    api.get<TransferWindowState>(`/seasons/${seasonId}/transfers/window`),

  /** Players at other clubs. Every filter is optional. */
  market: (seasonId: string, query: MarketQuery = {}) => {
    const params = new URLSearchParams()

    if (query.position !== undefined) params.set('position', String(query.position))
    if (query.minOverall !== undefined) params.set('minOverall', String(query.minOverall))
    if (query.maxAge !== undefined) params.set('maxAge', String(query.maxAge))
    if (query.maxPrice !== undefined) params.set('maxPrice', String(query.maxPrice))
    if (query.search) params.set('search', query.search)
    if (query.take !== undefined) params.set('take', String(query.take))
    if (query.shortlisted) params.set('shortlisted', 'true')

    const search = params.toString()

    return api.get<MarketPlayer[]>(
      `/seasons/${seasonId}/transfers/market${search ? `?${search}` : ''}`,
    )
  },

  /** The ids of the players on the manager's watch list. */
  shortlist: (seasonId: string) =>
    api.get<string[]>(`/seasons/${seasonId}/transfers/shortlist`),

  /** Puts a player on the watch list or takes him off; answers with the list as it now stands. */
  setShortlisted: (seasonId: string, playerId: string, shortlisted: boolean) =>
    shortlisted
      ? api.put<string[]>(`/seasons/${seasonId}/transfers/shortlist/${playerId}`)
      : api.delete<string[]>(`/seasons/${seasonId}/transfers/shortlist/${playerId}`),

  /** Bids the managed club has made and received. */
  offers: (seasonId: string) =>
    api.get<TransferOffer[]>(`/seasons/${seasonId}/transfers/offers`),

  /** Every move completed this season, whoever made it. */
  history: (seasonId: string) =>
    api.get<CompletedTransfer[]>(`/seasons/${seasonId}/transfers/history`),

  /**
   * Bid for a player. The selling club answers at once, so the result says
   * whether the signing went through or what it would have taken.
   */
  makeOffer: (seasonId: string, request: MakeOfferRequest) =>
    api.post<TransferOffer>(`/seasons/${seasonId}/transfers/offers`, request),

  /** Accept or turn down a bid for one of your players. */
  respond: (seasonId: string, offerId: string, accept: boolean) =>
    api.patch<TransferOffer>(`/seasons/${seasonId}/transfers/offers/${offerId}`, { accept }),

  /** Pull one of your own bids before it is answered. */
  withdraw: (seasonId: string, offerId: string) =>
    api.delete<TransferOffer>(`/seasons/${seasonId}/transfers/offers/${offerId}`),
}

/** Season-long loans in and out of the managed club. */
export const loanApi = {
  get: (seasonId: string) => api.get<Loans>(`/seasons/${seasonId}/loans`),

  /** Ask a club to lend you a young reserve; it answers at once. */
  borrow: (seasonId: string, playerId: string) =>
    api.post<LoanResult>(`/seasons/${seasonId}/loans/borrow`, { playerId }),

  /** Send one of your young players to a club that will start him. */
  lend: (seasonId: string, playerId: string) =>
    api.post<LoanResult>(`/seasons/${seasonId}/loans/lend`, { playerId }),
}

/** Scouts sent to watch players the manager knows only by estimate. */
export const opponentApi = {
  /** Undefined when the club has no match to come. */
  next: (seasonId: string) => api.get<OpponentReport | undefined>(`/seasons/${seasonId}/opponent`),
  /** The scout plays the next match out in the engine; slower than the report, so asked for apart. */
  advice: (seasonId: string) => api.get<ScoutAdviceReport | undefined>(`/seasons/${seasonId}/opponent/advice`),
}

export const scoutingApi = {
  get: (seasonId: string) => api.get<Scouting>(`/seasons/${seasonId}/scouting`),

  /** Send a scout; the report is in the week after next. */
  send: (seasonId: string, playerId: string) =>
    api.post<ScoutReport>(`/seasons/${seasonId}/scouting`, { playerId }),
}

/** A save that runs on from one season to the next. */
export const careerApi = {
  /** What the manager has won, and whether the year can be closed. */
  get: (seasonId: string) => api.get<Career>(`/seasons/${seasonId}/career`),

  /** Every finished league and cup of the save, with champions and top scorers. */
  history: (seasonId: string) => api.get<History>(`/seasons/${seasonId}/career/history`),

  /**
   * Closes the season and opens the next one: squads age, careers end, youth
   * players come through and the fixtures are redrawn.
   */
  nextSeason: (seasonId: string) =>
    api.post<SeasonRollover>(`/seasons/${seasonId}/career/next-season`),
}

export const matchApi = {
  /** Who plays, in which save, and whether it is over. */
  header: (matchId: string) => api.get<MatchHeader>(`/matches/${matchId}`),
  startLive: (matchId: string, request: StartLiveRequest) =>
    api.post<LiveState>(`/matches/${matchId}/start-live`, request),
  state: (matchId: string) => api.get<LiveState>(`/matches/${matchId}/live`),
  updateTactics: (matchId: string, request: TacticsUpdateRequest) =>
    api.patch<LiveState>(`/matches/${matchId}/tactics`, request),
  setSpeed: (matchId: string, speedMultiplier: number) =>
    api.post<LiveState>(`/matches/${matchId}/speed`, { speedMultiplier }),
  pause: (matchId: string) => api.post<LiveState>(`/matches/${matchId}/pause`),
  resume: (matchId: string) => api.post<LiveState>(`/matches/${matchId}/resume`),
  talk: (matchId: string, tone: TalkTone) =>
    api.post<LiveState>(`/matches/${matchId}/talk`, { tone }),
  finish: (matchId: string) => api.post<LiveState>(`/matches/${matchId}/finish`),
  /** The manager's answer to the decisive moment the match stands at. */
  answerMoment: (matchId: string, answer: MomentAnswerRequest) =>
    api.post<LiveState>(`/matches/${matchId}/moment`, answer),
  /** His order of penalty takers before a shoot-out: those named kick first. */
  shootoutOrder: (matchId: string, playerIds: string[]) =>
    api.post<LiveState>(`/matches/${matchId}/shootout-order`, { playerIds }),
}
