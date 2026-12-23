namespace TactIQ.Domain.Enums;

/// <summary>
/// Stored as an integer: new rounds go at the end, never in the middle, so the
/// numbers say nothing about the order rounds are played in.
/// </summary>
public enum CupRound
{
    /// <summary>The old post-season format's four groups; kept for older saves.</summary>
    GroupStage = 0,
    RoundOf16 = 1,
    QuarterFinal = 2,
    SemiFinal = 3,
    Final = 4,

    /// <summary>The single table every European club plays its first matches in.</summary>
    LeaguePhase = 5,

    /// <summary>Two legs between the clubs placed just outside the automatic places.</summary>
    KnockoutPlayoff = 6,
    /// <summary>
    /// A domestic cup's opening round, played by the weakest clubs to bring the
    /// field down to a power of two while the strongest wait with a bye.
    /// </summary>
    FirstRound = 7,

    /// <summary>A domestic cup's main draw when thirty-two clubs are left in it.</summary>
    RoundOf32 = 8
}
