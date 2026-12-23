namespace TactIQ.Domain.Enums;

/// <summary>
/// What the board asks of the manager for a season. Stored as a number, so a
/// new goal goes at the end.
/// </summary>
public enum BoardGoal
{
    None = 0,
    Title = 1,
    TopFour = 2,
    TopHalf = 3,
    Survive = 4,

    /// <summary>Finish in a second division's promotion places.</summary>
    Promotion = 5
}
