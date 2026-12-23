namespace TactIQ.Domain.Enums;

/// <summary>
/// What a player is out with. Stored as a number, so a new kind goes at the end.
/// </summary>
public enum InjuryKind
{
    None = 0,
    Knock = 1,
    Muscle = 2,
    Ligament = 3,
    Fracture = 4
}
