namespace TactIQ.Domain.Entities;

/// <summary>
/// One player's closed season at one club: written at the rollover, before
/// the year's matches are cleared, so his past seasons outlive them. A player
/// who changed clubs during the year has a line for each.
/// </summary>
public class PlayerSeasonLine
{
    public Guid Id { get; set; }

    public Guid SeasonId { get; set; }
    public Season Season { get; set; } = null!;

    public Guid PlayerId { get; set; }

    /// <summary>Which season of the save, counting from one.</summary>
    public int Year { get; set; }

    /// <summary>The club, named as it was that year.</summary>
    public Guid TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;

    public int Appearances { get; set; }
    public int Starts { get; set; }
    public int Minutes { get; set; }
    public int Goals { get; set; }
    public int Assists { get; set; }
    public double? AverageRating { get; set; }
    public int YellowCards { get; set; }
    public int RedCards { get; set; }
    public int PlayerOfTheMatch { get; set; }
    public int CleanSheets { get; set; }
}
