using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>How one competition finished in one year of a career.</summary>
public record SeasonRecordDto(
    int Year,
    string CompetitionName,
    string? Country,
    Guid? ChampionTeamId,
    string? ChampionTeamName,
    /// <summary>Where the managed club finished, if it played in this league.</summary>
    int? UserRank,
    int? UserPoints,
    decimal? UserBudget,
    /// <summary>True when the manager's own club won it.</summary>
    bool UserWon,
    CompetitionKind Kind = CompetitionKind.League,
    /// <summary>Who scored most in it; own goals do not count. Null before history kept it.</summary>
    string? TopScorerName = null,
    string? TopScorerTeamName = null,
    int? TopScorerGoals = null,
    /// <summary>The league's player of the season, by average match rating; null for cups.</summary>
    string? PlayerOfSeasonName = null,
    string? PlayerOfSeasonTeamName = null,
    double? PlayerOfSeasonRating = null,
    /// <summary>The same award among those 21 or younger.</summary>
    string? YoungPlayerName = null,
    string? YoungPlayerTeamName = null,
    double? YoungPlayerRating = null,
    /// <summary>The league's team of the season, goalkeeper first; null for cups and older years.</summary>
    IReadOnlyList<TeamOfSeasonPlayerDto>? TeamOfSeason = null);

/// <summary>One of a season's eleven: who, for whom, in which line, and his average rating.</summary>
public record TeamOfSeasonPlayerDto(string Name, string TeamName, Position Position, double Rating);

/// <summary>Every year of one competition, newest first.</summary>
public record CompetitionHistoryDto(
    string Name,
    CompetitionKind Kind,
    string? Country,
    IReadOnlyList<SeasonRecordDto> Years);

/// <summary>The record books of a save: every league and cup it has finished.</summary>
public record HistoryDto(IReadOnlyList<CompetitionHistoryDto> Competitions);

/// <summary>A player whose career ended, and the youngster who took his place.</summary>
public record RetirementDto(string Name, int Age, int Overall, string TeamName, string? ReplacedBy);

/// <summary>A player whose rating moved over the summer.</summary>
public record DevelopmentDto(string Name, int Age, int Before, int After, string TeamName);

/// <summary>What a year did, shown to the manager when the next one begins.</summary>
public record SeasonRolloverDto(
    /// <summary>The year just closed.</summary>
    int Year,
    /// <summary>The year now beginning.</summary>
    int NextYear,
    IReadOnlyList<SeasonRecordDto> Records,
    IReadOnlyList<RetirementDto> Retired,
    /// <summary>The biggest risers at the managed club, best first.</summary>
    IReadOnlyList<DevelopmentDto> Improved,
    /// <summary>The steepest decliners at the managed club.</summary>
    IReadOnlyList<DevelopmentDto> Declined,
    /// <summary>The manager's players whose contracts ran out, and where they went.</summary>
    IReadOnlyList<ReleasedDto>? Released = null,
    /// <summary>The board's verdict on the year; null outside Manager Mode.</summary>
    BoardVerdictDto? Board = null,
    /// <summary>The manager's year at a glance; null when he had no club.</summary>
    YearReviewDto? Review = null);

/// <summary>A player who left the manager's club when his contract ended.</summary>
public record ReleasedDto(string Name, int Age, int Overall, string? ToTeamName);

/// <summary>What the board made of the year, and the goal it sets for the next.</summary>
public record BoardVerdictDto(
    BoardGoal Goal,
    int TargetRank,
    int? FinishedRank,
    bool Met,
    int Confidence,
    bool Dismissed,
    string ClubName,
    BoardGoal NextGoal,
    int NextTargetRank);

/// <summary>A manager's record across every season he has played.</summary>
public record CareerDto(
    int CurrentYear,
    /// <summary>True once every competition is finished and the year can be closed.</summary>
    bool CanAdvance,
    string? UserTeamName,
    int TitlesWon,
    /// <summary>The league years only, newest first.</summary>
    IReadOnlyList<SeasonRecordDto> History,
    /// <summary>Everything the managed club has won, leagues and cups, newest first.</summary>
    IReadOnlyList<SeasonRecordDto>? Honours = null,
    /// <summary>The manager's standing, on the clubs' scale; zero before his first club.</summary>
    int Reputation = 0,
    /// <summary>Clubs offering him a job, the closest to his standing first.</summary>
    IReadOnlyList<JobOfferDto>? JobOffers = null,
    /// <summary>His spells at his clubs, first first, the current one counted to date.</summary>
    IReadOnlyList<ManagerSpellDto>? Spells = null,
    /// <summary>Every achievement, earned or not, in the order of the list.</summary>
    IReadOnlyList<AchievementDto>? Achievements = null);

/// <summary>One milestone of the manager's career, with the year it was earned, if it has been.</summary>
public record AchievementDto(string Kind, string Title, string Description, int? Year);

/// <summary>A spell at one club: the years it covered and its results in every competition.</summary>
public record ManagerSpellDto(
    string TeamName, int FromYear, int? ToYear, int Played, int Won, int Drawn, int Lost, int GoalsFor, int GoalsAgainst);

/// <summary>A club that wants the manager, and how strong its eleven is.</summary>
public record JobOfferDto(Guid TeamId, string TeamName, string? LogoUrl, string Country, int Division, double Strength);
