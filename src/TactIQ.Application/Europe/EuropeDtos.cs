using TactIQ.Application.Seasons;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Europe;

/// <summary>One European competition as the manager sees it: its table and every match.</summary>
public record EuropeOverviewDto(
    Guid CompetitionId,
    CompetitionKind Kind,
    string Name,
    CupRound? CurrentRound,
    Guid? WinnerTeamId,
    string? WinnerName,
    int DirectPlaces,
    int LastPlayoffPlace,
    IReadOnlyList<EuropeTableRowDto> Table,
    IReadOnlyList<MatchDto> Matches);

public record EuropeTableRowDto(
    int Rank,
    Guid TeamId,
    string TeamName,
    string? LogoUrl,
    string Country,
    int Played,
    int Won,
    int Drawn,
    int Lost,
    int GoalsFor,
    int GoalsAgainst,
    int Points,
    bool Eliminated);
