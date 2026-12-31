using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Seasons;

public record CreateSeasonRequest(string Name, GameMode GameMode, Guid? UserTeamId);

public record SetUserTeamRequest(Guid TeamId);

/// <summary>
/// The shape the manager started from and the eleven who start, each with the
/// spot they were placed on. The spot decides the job; see <c>PitchZones</c>.
/// </summary>
public record SetLineupRequest(string Formation, IReadOnlyList<LineupSpotRequest> Starters);

/// <summary>
/// One starter and where they stand, as percentages of the pitch: <c>X</c>
/// from the left touchline, <c>Y</c> up from the side's own goal line.
/// </summary>
public record LineupSpotRequest(Guid PlayerId, double X, double Y);

public record CompetitionSummaryDto(
    Guid Id,
    string Name,
    string? Country,
    CompetitionKind Kind,
    int TeamCount,
    int CurrentWeek,
    int TotalWeeks,
    CupRound? CurrentRound,
    Guid? WinnerTeamId,
    string? WinnerTeamName,
    bool IsFinished,
    /// <summary>For a league, the tier it is: 1 for the top flight.</summary>
    int Division = 1,
    /// <summary>For a league, what each end of its table leads to.</summary>
    LeagueZonesDto? Zones = null);

/// <summary>
/// How many places at each end of a league table lead somewhere: the
/// country's European places by its access list, promotion to the tier above
/// (outright, then the play-off places after them) and relegation to the one
/// below, each zero where there is none.
/// </summary>
public record LeagueZonesDto(
    int ChampionsLeague,
    int EuropaLeague,
    int ConferenceLeague,
    int Promotion,
    int Relegation,
    int Playoff = 0);

public record SeasonSummaryDto(
    Guid Id,
    string Name,
    GameMode GameMode,
    Guid? UserTeamId,
    string? UserTeamName,
    bool IsFinished,
    DateTime CreatedAt,
    IReadOnlyList<CompetitionSummaryDto> Competitions,
    /// <summary>The club that dismissed the manager, until he takes another job.</summary>
    string? SackedBy = null,
    /// <summary>Whether the manager plays the decisive moments of his live matches.</summary>
    bool DecisiveMoments = true,
    /// <summary>Whether those moments make sound.</summary>
    bool MomentSounds = true);

/// <summary>The save's settings the manager can change; each one left out stays as it is.</summary>
public record SeasonSettingsRequest(bool? DecisiveMoments = null, bool? MomentSounds = null);

public record PlayerDto(
    Guid Id,
    string Name,
    Position Position,
    PlayerRole Role,
    int ShirtNumber,
    int Age,
    string Nationality,
    int Pace,
    int Shooting,
    int Passing,
    int Dribbling,
    int Defending,
    int Physical,

    // Goalkeeping; zero for an outfield player, whose six above say everything.
    int Diving,
    int Handling,
    int Kicking,
    int Reflexes,
    int Speed,
    int Positioning,
    int Overall,
    bool IsStarter,
    int LineupSlot,
    double? PitchX,
    double? PitchY,
    PlayerRole? LineupRole,
    int Condition,
    int MatchesInjured,
    int MatchesSuspended,
    int YellowCards,
    bool IsAvailable,
    /// <summary>Recent form on the 1–10 scale of a match rating.</summary>
    double Form = 6.5,
    /// <summary>How the player feels, 0–100; 65 is content.</summary>
    int Morale = 65,
    /// <summary>Weekly wage in euros.</summary>
    decimal Wage = 0,
    /// <summary>Seasons left on his contract, counting this one.</summary>
    int ContractYears = 1,
    InjuryKind Injury = InjuryKind.None,
    /// <summary>The club that owns him, while he plays here on loan.</summary>
    Guid? LoanedFromTeamId = null,
    /// <summary>Matches he has played a part in this season.</summary>
    int SeasonAppearances = 0,
    /// <summary>True when the ratings are the manager's estimate, not a scout's report.</summary>
    bool IsEstimate = false,
    /// <summary>He has asked his club to sell him.</summary>
    bool TransferRequested = false,
    /// <summary>The manager has told him he will play in the next match.</summary>
    bool PlayingTimePromised = false,
    /// <summary>A promise to him was broken this season, so he believes no other.</summary>
    bool PromiseBroken = false,
    /// <summary>How far his rating moved last summer; null before his first summer in the save.</summary>
    int? RatingChange = null);

public record TeamDto(
    Guid Id,
    string Name,
    string Country,
    string? LogoUrl,
    string Formation,
    double AttackRating,
    double DefenseRating,
    double TeamOverall,
    IReadOnlyList<PlayerDto> Players,
    TeamInstructionsDto Instructions,
    /// <summary>The tier of the country's pyramid the club plays in: 1 for the top flight.</summary>
    int Division = 1,
    /// <summary>How hard the club trains: Low, Normal or High.</summary>
    InstructionLevel Training = InstructionLevel.Normal,
    /// <summary>The named set-piece takers; null leaves it to the best man on the pitch.</summary>
    Guid? CornerTakerId = null,
    Guid? FreeKickTakerId = null,
    Guid? PenaltyTakerId = null,
    /// <summary>The captain: the man named, or the natural leader while none is.</summary>
    Guid? CaptainId = null);

/// <summary>The managed club's training load.</summary>
public record SetTrainingRequest(InstructionLevel Level);

/// <summary>The managed club's set-piece takers; a null leaves that one to the best man on the pitch.</summary>
public record SetCaptainRequest(Guid PlayerId);

public record SetPieceTakersRequest(Guid? CornerTakerId, Guid? FreeKickTakerId, Guid? PenaltyTakerId);

/// <summary>The manager's five standing instructions.</summary>
public record TeamInstructionsDto(
    InstructionLevel Pressing,
    InstructionLevel Tempo,
    InstructionLevel Width,
    InstructionLevel DefensiveLine,
    InstructionLevel Directness)
{
    public static TeamInstructionsDto From(TeamInstructions i) =>
        new(i.Pressing, i.Tempo, i.Width, i.DefensiveLine, i.Directness);

    public void ApplyTo(TeamInstructions target)
    {
        foreach (var level in new[] { Pressing, Tempo, Width, DefensiveLine, Directness })
        {
            if (!Enum.IsDefined(level))
                throw new ArgumentException("Tapşırığın səviyyəsi yanlışdır.");
        }

        target.Pressing = Pressing;
        target.Tempo = Tempo;
        target.Width = Width;
        target.DefensiveLine = DefensiveLine;
        target.Directness = Directness;
    }
}

public record MatchEventDto(
    int Minute,
    MatchEventType EventType,
    Guid TeamId,
    string Description,
    Guid? PlayerId,
    Guid? AssistPlayerId);

public record MatchDto(
    Guid Id,
    Guid CompetitionId,
    string CompetitionName,
    CompetitionKind Kind,
    int WeekNumber,
    string? GroupName,
    CupRound? Round,
    int? Leg,
    Guid? TieId,
    int? HomePenalties,
    int? AwayPenalties,
    Guid HomeTeamId,
    string HomeTeamName,
    string? HomeTeamLogoUrl,
    Guid AwayTeamId,
    string AwayTeamName,
    string? AwayTeamLogoUrl,
    int HomeGoals,
    int AwayGoals,
    bool IsPlayed,
    bool IsUserMatch,
    IReadOnlyList<MatchEventDto> Events,
    int Day);

public record StandingsRowDto(
    int Rank,
    Guid TeamId,
    string TeamName,
    string? LogoUrl,
    int Played,
    int Won,
    int Drawn,
    int Lost,
    int GoalsFor,
    int GoalsAgainst,
    int GoalDifference,
    int Points,
    /// <summary>The last five results in this competition, oldest first: W, D or L.</summary>
    string Form = "");

public record SimulateWeekResult(
    Guid CompetitionId,
    int WeekNumber,
    IReadOnlyList<MatchDto> SimulatedMatches,
    MatchDto? PendingUserMatch,
    int NextWeek,
    bool CompetitionFinished);
