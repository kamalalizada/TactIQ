using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>A match settled at once plays the manager's plan, not the computer's.</summary>
public class ManagedSideTests
{
    [Fact]
    public void TheManagersSideNeverChangesItsTacticsOnItsOwn()
    {
        var engine = new MatchEngine(new Random(9));
        var weakNotes = 0;
        for (var i = 0; i < 40; i++)
        {
            var strong = TestTeamFactory.CreateWithBench("Strong", 82);
            var weak = TestTeamFactory.CreateWithBench("Weak", 70);
            var result = engine.SimulateInstant(strong, weak, managedTeamId: weak.Id);
            weakNotes += result.Events.Count(e =>
                e.EventType == MatchEventType.TacticChange && e.Description.StartsWith("Taktika (Weak)"));
        }

        Assert.Equal(0, weakNotes);
    }

    [Fact]
    public void TheAssistantKeepsTheManagersStyleAndInstructionsWhenLosingLate()
    {
        var team = TestTeamFactory.CreateWithBench("Mine", 75);
        team.Instructions = new TeamInstructions { Pressing = InstructionLevel.Low, Width = InstructionLevel.High };
        var engine = new MatchEngine(new Random(3));
        var own = engine.CreateSide(team, isHome: true, TacticalStyle.Defensive);
        var opponent = engine.CreateSide(TestTeamFactory.CreateWithBench("Them", 75), isHome: false, TacticalStyle.Balanced);
        opponent.Goals = 2;

        var assistant = AiManager.Assistant(new Random(3), own);
        own.Manager = assistant;
        assistant.Act(own, opponent, 85);

        Assert.Equal(TacticalStyle.Defensive, own.Style);
        Assert.Equal(InstructionLevel.Low, own.Instructions.Pressing);
        Assert.Equal(InstructionLevel.High, own.Instructions.Width);
    }

    [Fact]
    public void TheManagersTiredStarterIsNotRestedBeforeKickOff()
    {
        var team = TestTeamFactory.CreateWithBench("Mine", 75, benchLevel: 80);
        var tired = team.Players.First(p => p.IsStarter && p.Position != Position.GK);
        tired.Condition = 55;

        var engine = new MatchEngine(new Random(4));
        var result = engine.SimulateInstant(team, TestTeamFactory.CreateWithBench("Them", 75), managedTeamId: team.Id);

        Assert.Contains(result.Statistics!.Players, p => p.PlayerId == tired.Id && p.Started);
    }
}
