namespace TactIQ.Domain.Enums;

/// <summary>
/// Stored as an integer: new kinds go at the end, never in the middle.
/// </summary>
public enum CompetitionKind
{
    /// <summary>A double round-robin domestic league.</summary>
    League = 0,

    /// <summary>
    /// Europe's first competition. Older saves played it after the season as
    /// groups and knockouts; newer ones play a 36-club league phase in-season.
    /// </summary>
    ChampionsLeague = 1,

    /// <summary>Straight knockout played after the domestic season.</summary>
    DomesticCup = 2,

    /// <summary>Europe's second competition: a 24-club league phase, then knockouts.</summary>
    EuropaLeague = 3,

    /// <summary>Europe's third competition: a 16-club league phase, then knockouts.</summary>
    ConferenceLeague = 4
}
