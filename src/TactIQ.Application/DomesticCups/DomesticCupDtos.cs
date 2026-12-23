using TactIQ.Application.Seasons;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.DomesticCups;

/// <summary>One country's cup as the cup page shows it.</summary>
public record DomesticCupDto(
    Guid Id,
    string Name,
    string Country,
    /// <summary>The round being played; after the final, still the final.</summary>
    CupRound? CurrentRound,
    Guid? WinnerTeamId,
    string? WinnerTeamName,
    /// <summary>Whether the manager's club entered this cup.</summary>
    bool UserEntered,
    /// <summary>Whether the manager's club is still in it.</summary>
    bool UserStillIn,
    IReadOnlyList<DomesticCupRoundDto> Rounds);

/// <summary>A round of a cup: when it is played, and its ties once drawn.</summary>
public record DomesticCupRoundDto(
    CupRound Round,
    int Week,
    IReadOnlyList<MatchDto> Matches);
