namespace TactIQ.Application.Simulation;

/// <summary>One side's numbers for a match, kept as the match is played.</summary>
public class TeamStatLine
{
    public Guid TeamId { get; set; }

    /// <summary>Share of the ball, 0–100.</summary>
    public int Possession { get; set; }

    public int Shots { get; set; }
    public int ShotsOnTarget { get; set; }
    public int ShotsBlocked { get; set; }

    /// <summary>Expected goals: the summed chance of every shot going in.</summary>
    public double Xg { get; set; }

    public int Corners { get; set; }

    /// <summary>Goals from corners, free kicks and penalties.</summary>
    public int SetPieceGoals { get; set; }

    public int FreeKicks { get; set; }
    public int Penalties { get; set; }
    public int Fouls { get; set; }
    public int YellowCards { get; set; }
    public int RedCards { get; set; }
    public int Saves { get; set; }

    /// <summary>Attacks begun down the left, through the middle and down the right.</summary>
    public int[] AttacksByLane { get; set; } = [0, 0, 0];

    public int Substitutions { get; set; }
}

/// <summary>One player's numbers for a match.</summary>
public class PlayerStatLine
{
    public Guid PlayerId { get; set; }
    public Guid TeamId { get; set; }
    public int Minutes { get; set; }
    public bool Started { get; set; }

    public int Goals { get; set; }
    public int Assists { get; set; }
    public int Shots { get; set; }
    public int ShotsOnTarget { get; set; }
    public double Xg { get; set; }

    /// <summary>Passes that set up a shot.</summary>
    public int KeyPasses { get; set; }

    /// <summary>Attacks broken up: tackles and interceptions together.</summary>
    public int Tackles { get; set; }

    public int Blocks { get; set; }
    public int Saves { get; set; }
    public int GoalsConceded { get; set; }
    public int Fouls { get; set; }
    public int YellowCards { get; set; }
    public int RedCards { get; set; }
    public int OwnGoals { get; set; }
    public int PenaltiesScored { get; set; }
    public int PenaltiesMissed { get; set; }

    /// <summary>Match rating, 3.0–10.0, or null for under ten minutes on the pitch.</summary>
    public double? Rating { get; set; }
}

/// <summary>Everything a match measured, for both sides.</summary>
public record MatchStatistics(
    TeamStatLine Home,
    TeamStatLine Away,
    IReadOnlyList<PlayerStatLine> Players,
    Guid? PlayerOfTheMatchId,
    /// <summary>The manager's decisive moments, for a match he played live with them on.</summary>
    MomentTally? Moments = null);

/// <summary>
/// How the manager did in one match's decisive moments: the strikes he took and
/// scored, the kicks against him he faced and kept out. A shoot-out's kicks count.
/// </summary>
public record MomentTally(Guid TeamId, int Taken, int Scored, int Faced, int Saved);
