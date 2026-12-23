using TactIQ.Domain.Enums;

namespace TactIQ.Domain.Entities;

public class Match
{
    public Guid Id { get; set; }

    public Guid CompetitionId { get; set; }
    public Competition Competition { get; set; } = null!;

    /// <summary>League week, or the leg number for a cup tie.</summary>
    public int WeekNumber { get; set; }

    /// <summary>
    /// Day of the season week, 1–7. European nights fall on days 2–4 and the
    /// league round on day 6, which is also what every match from before the
    /// days existed is taken to have been.
    /// </summary>
    public int Day { get; set; } = 6;

    /// <summary>Group letter during a Champions League group stage.</summary>
    public string? GroupName { get; set; }

    /// <summary>Set on cup ties only.</summary>
    public CupRound? Round { get; set; }

    /// <summary>1 or 2 for a two-legged tie; the final is a single match.</summary>
    public int? Leg { get; set; }

    /// <summary>Ties the two legs of a cup tie together.</summary>
    public Guid? TieId { get; set; }

    public Guid HomeTeamId { get; set; }
    public Team HomeTeam { get; set; } = null!;

    public Guid AwayTeamId { get; set; }
    public Team AwayTeam { get; set; } = null!;

    public int HomeGoals { get; set; }
    public int AwayGoals { get; set; }
    public bool IsPlayed { get; set; }

    /// <summary>Filled when a tie had to be settled from the spot.</summary>
    public int? HomePenalties { get; set; }
    public int? AwayPenalties { get; set; }

    public List<MatchEvent> Events { get; set; } = [];

    /// <summary>
    /// What the home club took at the gate, in euros. Null until the week's
    /// books have paid it, so a match played late, live, is paid the next time.
    /// </summary>
    public decimal? GateReceipts { get; set; }

    /// <summary>
    /// The match's numbers — possession, shots, expected goals, corners, and
    /// every player's line and rating — as JSON. Null for matches played
    /// before the engine kept them.
    /// </summary>
    public string? StatisticsJson { get; set; }
    public List<TeamTactics> Tactics { get; set; } = [];

    public bool WentToPenalties => HomePenalties is not null && AwayPenalties is not null;
}
