namespace TactIQ.Domain.Enums;

/// <summary>
/// The shirt sponsor's deal a club signed for the season. Stored as a number,
/// so a new kind goes at the end.
/// </summary>
public enum SponsorDeal
{
    /// <summary>Not yet signed: the offers are open until the third week.</summary>
    None = 0,

    /// <summary>The whole sum at signing.</summary>
    Fixed = 1,

    /// <summary>Half at signing, then a bonus for every league win.</summary>
    PerWin = 2,

    /// <summary>A little at signing, then a large bonus for finishing where expected or higher.</summary>
    Finish = 3
}
