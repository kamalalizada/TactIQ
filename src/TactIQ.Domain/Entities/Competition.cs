using TactIQ.Domain.Enums;

namespace TactIQ.Domain.Entities;

/// <summary>A tournament inside a season: a domestic league or the Champions League.</summary>
public class Competition
{
    public Guid Id { get; set; }
    public Guid SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    /// <summary>Country for a domestic league; null for continental competitions.</summary>
    public string? Country { get; set; }

    /// <summary>For a domestic league, the tier it is: 1 for the top flight.</summary>
    public int Division { get; set; } = 1;

    /// <summary>The key the league's money is looked up by; see <see cref="Team.LeagueKey"/>.</summary>
    public string? LeagueKey => Country is null ? null : Leagues.Key(Country, Division);

    public CompetitionKind Kind { get; set; }

    public int TeamCount { get; set; }

    /// <summary>League week, or the round a knockout has reached.</summary>
    public int CurrentWeek { get; set; } = 1;

    public CupRound? CurrentRound { get; set; }

    public Guid? WinnerTeamId { get; set; }

    /// <summary>
    /// Whether the end-of-season money has gone out. A finished league is
    /// looked at again every time a week is simulated, so without this the
    /// same prize would be paid over and over.
    /// </summary>
    public bool PrizesPaid { get; set; }

    /// <summary>Which clubs take part. The Champions League draws from every league.</summary>
    public List<CompetitionEntry> Entries { get; set; } = [];
    public List<Match> Matches { get; set; } = [];

    public int TotalWeeks => Kind == CompetitionKind.League ? 2 * (TeamCount - 1) : 0;

    public bool IsFinished => Kind == CompetitionKind.League
        ? CurrentWeek > TotalWeeks
        : WinnerTeamId is not null;
}

/// <summary>Joins a club to a competition it plays in.</summary>
public class CompetitionEntry
{
    public Guid Id { get; set; }

    public Guid CompetitionId { get; set; }
    public Competition Competition { get; set; } = null!;

    public Guid TeamId { get; set; }
    public Team Team { get; set; } = null!;

    /// <summary>Group letter during a Champions League group stage.</summary>
    public string? GroupName { get; set; }

    public bool Eliminated { get; set; }
}
