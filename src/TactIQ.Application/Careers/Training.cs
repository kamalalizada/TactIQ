using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// How hard a club trains between matches, and what that costs and buys.
///
/// The week's effect is on condition: light training leaves the squad
/// fresher on the league day, heavy training leaves it heavier-legged, and a
/// tired side loses more players to injury. The season's effect comes in the
/// summer: a club that trained hard for most of the year brings its young
/// players on faster and wears its veterans out sooner; one that trained
/// lightly keeps its veterans going longer and its youngsters stand still.
/// Normal changes nothing, which is how every computer club trains.
/// </summary>
public static class Training
{
    /// <summary>Condition a week of training adds (light) or takes (heavy).</summary>
    public const int ConditionShift = 4;

    /// <summary>Up to this age heavy training adds a point in the summer.</summary>
    public const int YoungAge = 23;

    /// <summary>From this age the regime changes how fast a player declines.</summary>
    public const int VeteranAge = 30;

    /// <summary>Above this a young player is too good for training alone to lift.</summary>
    private const int GrowthCap = 88;

    /// <summary>A week's training for one club: condition moves, and the week is counted.</summary>
    public static void ApplyWeek(Team team, IEnumerable<Player> squad)
    {
        var shift = team.Training switch
        {
            InstructionLevel.Low => ConditionShift,
            InstructionLevel.High => -ConditionShift,
            _ => 0
        };

        if (team.Training == InstructionLevel.High)
            team.HeavyTrainingWeeks++;
        else if (team.Training == InstructionLevel.Low)
            team.LightTrainingWeeks++;

        if (shift == 0)
            return;

        foreach (var player in squad)
            player.Condition = Math.Clamp(player.Condition + shift, 0, 100);
    }

    /// <summary>
    /// What the club's year of training amounted to: heavy or light only if
    /// it trained that way for more than half the weeks it played.
    /// </summary>
    public static InstructionLevel Regime(int heavyWeeks, int lightWeeks, int weeks)
    {
        if (weeks <= 0)
            return InstructionLevel.Normal;
        if (heavyWeeks * 2 > weeks)
            return InstructionLevel.High;
        if (lightWeeks * 2 > weeks)
            return InstructionLevel.Low;
        return InstructionLevel.Normal;
    }

    /// <summary>
    /// How a year's regime moves a player's summer change. Heavy training adds
    /// a point to a young player and takes one from a veteran; light training
    /// spares a declining veteran a point, but never makes him better.
    /// </summary>
    public static int Adjust(InstructionLevel regime, int age, int overall, int delta) => regime switch
    {
        InstructionLevel.High when age <= YoungAge && overall < GrowthCap => delta + 1,
        InstructionLevel.High when age >= VeteranAge => delta - 1,
        InstructionLevel.Low when age >= VeteranAge && delta < 0 => delta + 1,
        _ => delta
    };
}
