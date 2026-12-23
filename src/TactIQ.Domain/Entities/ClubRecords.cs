namespace TactIQ.Domain.Entities;

/// <summary>
/// The club's records from the seasons already closed in this save: the
/// widest win, the heaviest defeat and the most goals one player scored in a
/// season. The season being played is read from its matches and set against
/// these; record transfers are read from the transfer history, which is kept.
/// </summary>
public class ClubRecords
{
    public int BiggestWinFor { get; set; }
    public int BiggestWinAgainst { get; set; }
    public string? BiggestWinOpponent { get; set; }
    /// <summary>The season it came in; 0 while there is none.</summary>
    public int BiggestWinYear { get; set; }

    public int HeaviestDefeatFor { get; set; }
    public int HeaviestDefeatAgainst { get; set; }
    public string? HeaviestDefeatOpponent { get; set; }
    public int HeaviestDefeatYear { get; set; }

    /// <summary>Goals in all competitions in one season.</summary>
    public int TopScorerGoals { get; set; }
    public string? TopScorerName { get; set; }
    public int TopScorerYear { get; set; }
}
