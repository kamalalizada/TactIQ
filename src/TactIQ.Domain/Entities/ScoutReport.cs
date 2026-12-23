namespace TactIQ.Domain.Entities;

/// <summary>
/// A scout sent to watch a player for the manager. Until it is ready the
/// manager sees only an estimate of the player; once it is, he sees him as he
/// is, for the rest of the save.
/// </summary>
public class ScoutReport
{
    public Guid Id { get; set; }

    public Guid SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    /// <summary>The player watched. Kept as a bare id: a report outlives a retirement harmlessly.</summary>
    public Guid PlayerId { get; set; }

    public string PlayerName { get; set; } = string.Empty;

    /// <summary>The year and week from which the report is in hand.</summary>
    public int ReadyYear { get; set; }
    public int ReadyWeek { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Whether the report is in hand at this point of the save.</summary>
    public bool IsReadyAt(int year, int week) =>
        year > ReadyYear || (year == ReadyYear && week >= ReadyWeek);
}
