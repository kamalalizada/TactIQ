using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The width instruction is a real choice: between even sides no width wins
/// by default, against a weak centre playing narrow pays and against a weak
/// flank playing wide does. Before the chance quality by channel, narrow won
/// every match-up, a weak flank or not.
/// </summary>
public class WidthBalanceTests
{
    private const int Matches = 4000;

    [Fact]
    public void BetweenEvenSidesNoWidthWinsByDefault()
    {
        var narrow = GoalDifference(InstructionLevel.Low, weaken: null);
        var wide = GoalDifference(InstructionLevel.High, weaken: null);

        Assert.True(Math.Abs(narrow - wide) < 0.10, $"narrow {narrow:0.000}, wide {wide:0.000}");
    }

    [Fact]
    public void AgainstAWeakCentreNarrowPays()
    {
        var narrow = GoalDifference(InstructionLevel.Low, weaken: [PlayerRole.CB, PlayerRole.CM]);
        var wide = GoalDifference(InstructionLevel.High, weaken: [PlayerRole.CB, PlayerRole.CM]);

        Assert.True(narrow - wide > 0.04, $"narrow {narrow:0.000}, wide {wide:0.000}");
    }

    [Fact]
    public void AgainstAWeakFlankWidePays()
    {
        var narrow = GoalDifference(InstructionLevel.Low, weaken: [PlayerRole.RB, PlayerRole.RM]);
        var wide = GoalDifference(InstructionLevel.High, weaken: [PlayerRole.RB, PlayerRole.RM]);

        Assert.True(wide - narrow > 0.02, $"narrow {narrow:0.000}, wide {wide:0.000}");
    }

    /// <summary>The home side's average goal difference with the given width against an even side.</summary>
    private static double GoalDifference(InstructionLevel width, PlayerRole[]? weaken)
    {
        var engine = new MatchEngine(new Random(77));
        double difference = 0;

        for (var i = 0; i < Matches; i++)
        {
            var us = TestTeamFactory.CreateWithBench("Us", 75);
            var them = TestTeamFactory.CreateWithBench("Them", 75);
            if (weaken is not null)
                foreach (var p in them.Players.Where(p => p.IsStarter && weaken.Contains(p.Role)))
                {
                    p.Defending -= 15;
                    p.Physical -= 10;
                    p.Pace -= 10;
                }

            var home = engine.CreateSide(us, isHome: true, TacticalStyle.Balanced);
            var away = engine.CreateSide(them, isHome: false, TacticalStyle.Balanced);
            home.Instructions.Width = width;

            for (var minute = 1; minute <= EngineConstants.RegularTimeMinutes; minute++)
                engine.PlayMinute(home, away, minute);

            difference += home.Goals - away.Goals;
        }

        return difference / Matches;
    }
}
