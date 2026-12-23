using TactIQ.Application.Finances;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>The manager's office: the club's books, the board, and the contracts to see to.</summary>
public record ClubOfficeDto(
    Guid? TeamId,
    string? TeamName,
    ClubFinancesDto? Finances,
    BoardDto Board,
    IReadOnlyList<ContractDto> Contracts,
    /// <summary>The academy's boys waiting on the manager's word until next summer.</summary>
    IReadOnlyList<ProspectDto>? Academy = null);

/// <summary>A boy from the academy, and what he would be paid on a first contract.</summary>
public record ProspectDto(
    Guid Id, string Name, Position Position, PlayerRole Role, int Age, string Nationality, int Overall,
    decimal Wage, int Pace, int Shooting, int Passing, int Dribbling, int Defending, int Physical);

/// <summary>A week of the club's money.</summary>
public record ClubFinancesDto(
    decimal Budget,
    /// <summary>The part of the income paid every week; the rest is taken at the gate.</summary>
    decimal WeeklyIncome,
    decimal WageBill,
    /// <summary>Weekly income less wages and the backroom: what the budget moves by each week, before the gate and prize money.</summary>
    decimal WeeklyNet,
    /// <summary>What the club's home matches have taken at the gate this season.</summary>
    decimal GateThisSeason = 0,
    int HomeMatchesPaid = 0,
    /// <summary>The last home match's takings, and whom it was against.</summary>
    decimal? LastGate = null,
    string? LastGateOpponent = null,
    StadiumDto? Stadium = null,
    /// <summary>The season being played, by where the money came from and went.</summary>
    LedgerDto? ThisSeason = null,
    /// <summary>The season before, closed at rollover; null in a save's first season.</summary>
    LedgerDto? LastSeason = null,
    /// <summary>The backroom: fitness coach, physio and youth coach.</summary>
    IReadOnlyList<StaffPostDto>? Staff = null,
    /// <summary>What the backroom costs a week above ordinary staff.</summary>
    decimal StaffBill = 0,
    /// <summary>The shirt sponsor: the deal signed, or the offers while they are open.</summary>
    SponsorDto? Sponsor = null,
    /// <summary>The budget at the end of each week of the year so far, oldest first.</summary>
    IReadOnlyList<BudgetPointDto>? BudgetHistory = null);

/// <summary>The club's budget at the end of one week.</summary>
public record BudgetPointDto(int Week, decimal Budget);

/// <summary>The season's sponsor deal, what it has paid so far, and the offers while still open.</summary>
public record SponsorDto(
    SponsorDeal Deal,
    string Title,
    bool IsOpen,
    /// <summary>The season week the offers close at; then an unsigned club takes the sure sum.</summary>
    int Deadline,
    decimal EarnedThisSeason,
    IReadOnlyList<SponsorOfferDto> Offers);

public record SponsorOfferDto(SponsorDeal Deal, string Title, decimal SigningFee, string Description);

public record SignSponsorRequest(SponsorDeal Deal);

/// <summary>One backroom post: who holds it now, and what each level would cost and do.</summary>
public record StaffPostDto(StaffRole Role, string Title, int Level, IReadOnlyList<StaffLevelDto> Levels);

/// <param name="UpFront">Paid at once on taking this level now: a youth
/// coach's extra wage for the weeks of the season already gone.</param>
public record StaffLevelDto(int Level, string Name, decimal WeeklyCost, string Effect, decimal UpFront = 0);

public record SetStaffRequest(StaffRole Role, int Level);

/// <summary>A club's records, this save: the season being played counts as soon as it beats one.</summary>
public record ClubRecordsDto(
    MatchRecordDto? BiggestWin,
    MatchRecordDto? HeaviestDefeat,
    ScorerRecordDto? TopScorer,
    TransferRecordDto? RecordSigning,
    TransferRecordDto? RecordSale);

public record MatchRecordDto(int GoalsFor, int GoalsAgainst, string Opponent, int Year);

/// <summary>Goals in one season for the club, every competition.</summary>
public record ScorerRecordDto(string Name, int Goals, int Year);

/// <summary>A fee, with the club on the other side of it.</summary>
public record TransferRecordDto(string PlayerName, string OtherClub, decimal Fee, int Year);

/// <summary>A season of a club's money: what came in and went out, by kind.</summary>
public record LedgerDto(
    decimal Income,
    decimal Gate,
    decimal Prizes,
    decimal Sales,
    decimal BoardGrants,
    decimal Sponsor,
    decimal Wages,
    decimal Purchases,
    decimal Building,
    decimal Scouting,
    decimal Staff,
    decimal TotalIn,
    decimal TotalOut,
    decimal Balance);

/// <summary>The ground: what has been built, and what the next stand would cost and bring.</summary>
public record StadiumDto(
    int Stands,
    int MaxStands,
    /// <summary>How much bigger the ground is than the one the club started with, in percent.</summary>
    int ExtraCapacityPercent,
    /// <summary>Weeks until the stand being built opens; 0 when nothing is being built.</summary>
    int WeeksLeft,
    /// <summary>The next stand's price; null once the ground is at its largest.</summary>
    decimal? NextCost,
    /// <summary>What the next stand adds to a season of home league gates at an ordinary crowd.</summary>
    decimal SeasonGain,
    /// <summary>Why a stand cannot be started now, or null.</summary>
    string? Blocked);

/// <summary>What the board asks and how it feels about the manager.</summary>
public record BoardDto(
    BoardGoal Goal,
    int TargetRank,
    int Confidence,
    /// <summary>The club's place in its league now; null before a ball is kicked.</summary>
    int? CurrentRank,
    int LeagueSize,
    /// <summary>The club that dismissed the manager, until he takes another.</summary>
    string? SackedBy,
    /// <summary>Why he cannot ask the board for transfer money now, or null if he can.</summary>
    string? BudgetAskBlocked = null);

/// <summary>The board's answer to a request for transfer money, and the office as it now stands.</summary>
public record BudgetAnswerDto(bool Granted, decimal Amount, int ConfidenceChange, string Message, ClubOfficeDto Office);

/// <summary>One player's contract, and what he would ask to stay.</summary>
public record ContractDto(
    Guid PlayerId,
    string Name,
    Position Position,
    int Age,
    int Overall,
    int Morale,
    decimal Wage,
    int ContractYears,
    /// <summary>The weekly wage he asks to renew.</summary>
    decimal Demand,
    /// <summary>False when he is too unhappy to discuss staying.</summary>
    bool WillTalk,
    /// <summary>The longest new contract he will sign, in seasons after this one.</summary>
    int MaxYears,
    /// <summary>He has asked to leave, which is why he will not talk.</summary>
    bool TransferRequested = false);

public record RenewContractRequest(int Years);

/// <summary>One answer the manager may give the press, and what it will do.</summary>
public record PressOptionDto(PressAnswer Answer, string Label, string Hint);

/// <summary>
/// The press conference after the manager's latest match, or why there is none:
/// he has already spoken, or his club has not played yet.
/// </summary>
public record PressConferenceDto(
    bool Available,
    string? Reason,
    Guid? MatchId,
    string? Opponent,
    bool? AtHome,
    int? GoalsFor,
    int? GoalsAgainst,
    string? Competition,
    IReadOnlyList<PressOptionDto> Options);

/// <summary>What came of the manager's answer.</summary>
public record PressResultDto(
    string Message,
    int PlayersLifted,
    int PlayersHurt,
    int ConfidenceChange);

public record PressAnswerRequest(PressAnswer Answer);
