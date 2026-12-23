namespace TactIQ.Domain.Enums;

/// <summary>
/// How far a team instruction is pushed. Stored in the database, so new
/// values go at the end.
/// </summary>
public enum InstructionLevel
{
    Low = 0,
    Normal = 1,
    High = 2
}
