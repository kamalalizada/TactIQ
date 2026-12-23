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

    /// <summary>
    /// A country's own cup: a straight knockout of single matches between its
    /// league's clubs, played midweek through the season. The winner earns a
    /// Europa League place.
    /// </summary>
    DomesticCup = 2,

    /// <summary>Europe's second competition: a 24-club league phase, then knockouts.</summary>
    EuropaLeague = 3,

    /// <summary>Europe's third competition: a 16-club league phase, then knockouts.</summary>
    ConferenceLeague = 4,

    /// <summary>
    /// A second division's promotion play-off: its third to sixth play single
    /// matches after the leagues end, and the winner is the third club up.
    /// </summary>
    PromotionPlayoff = 5
}
