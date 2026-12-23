using TactIQ.Domain.Enums;

namespace TactIQ.Domain.Entities;

/// <summary>
/// The manager's standing orders beyond the shape and the style: how hard
/// to press, how quickly to play, how wide, how high the back line stands
/// and how directly the ball goes forward. Every one at Normal plays the
/// game as it was before there were instructions.
/// </summary>
public class TeamInstructions
{
    /// <summary>Low sits off and saves legs; High hunts the ball and fouls more.</summary>
    public InstructionLevel Pressing { get; set; } = InstructionLevel.Normal;

    /// <summary>Low is patient and keeps the ball; High attacks more often with worse chances.</summary>
    public InstructionLevel Tempo { get; set; } = InstructionLevel.Normal;

    /// <summary>Low keeps play through the middle; High goes down the flanks and crosses.</summary>
    public InstructionLevel Width { get; set; } = InstructionLevel.Normal;

    /// <summary>Low drops deep and gives fewer good chances; High squeezes the pitch but is open to pace in behind.</summary>
    public InstructionLevel DefensiveLine { get; set; } = InstructionLevel.Normal;

    /// <summary>Low passes short and keeps the ball; High goes long, quicker but rougher.</summary>
    public InstructionLevel Directness { get; set; } = InstructionLevel.Normal;

    public TeamInstructions Copy() => (TeamInstructions)MemberwiseClone();
}
