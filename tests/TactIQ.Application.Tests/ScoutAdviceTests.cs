using TactIQ.Application.Opponents;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The scout plays the coming match in the engine many times over and
/// suggests only the changes that clearly do better there.
/// </summary>
public class ScoutAdviceTests
{
    [Fact]
    public void AgainstAWeakCentreAWideSideIsToldToPlayNarrow()
    {
        var ours = TestTeamFactory.CreateWithBench("Us", 75);
        ours.Instructions.Width = InstructionLevel.High;
        var theirs = TestTeamFactory.CreateWithBench("Them", 75);
        foreach (var p in theirs.Players.Where(p => p.IsStarter && p.Role is PlayerRole.CB or PlayerRole.CM))
        {
            p.Defending -= 25;
            p.Physical -= 15;
            p.Pace -= 15;
        }

        var advice = ScoutAdvice.Advise(ours, theirs, userIsHome: true, seed: 7);

        var width = Assert.Single(advice, a => a.Instruction == "width");
        Assert.Equal(InstructionLevel.Low, width.Level);
        Assert.StartsWith("Oyunun eni: \"Dar\" edin.", width.Text);
        Assert.Contains("indiki \"Geniş\" ilə", width.Text);
    }

    [Fact]
    public void EverySuggestionClearlyBeatsTheSideAsItStands()
    {
        var ours = TestTeamFactory.CreateWithBench("Us", 75);
        ours.Instructions.Width = InstructionLevel.High;
        ours.Instructions.Pressing = InstructionLevel.High;
        var theirs = TestTeamFactory.CreateWithBench("Them", 80);

        var advice = ScoutAdvice.Advise(ours, theirs, userIsHome: false, seed: 3);

        Assert.InRange(advice.Count, 0, ScoutAdvice.MaxAdvice);
        Assert.All(advice, a => Assert.True(a.Points - a.CurrentPoints >= ScoutAdvice.PointsEdge - 0.01));
        Assert.Equal(advice.Count, advice.Select(a => a.Instruction).Distinct().Count());
    }

    [Fact]
    public void TheSameMatchGetsTheSameAdvice()
    {
        var ours = TestTeamFactory.CreateWithBench("Us", 75);
        ours.Instructions.Width = InstructionLevel.High;
        var theirs = TestTeamFactory.CreateWithBench("Them", 75);

        var first = ScoutAdvice.Advise(ours, theirs, userIsHome: true, seed: 11);
        var second = ScoutAdvice.Advise(ours, theirs, userIsHome: true, seed: 11);

        Assert.Equal(first, second);
    }

    [Fact]
    public void ScoutingTheMatchLeavesBothSquadsAsTheyWere()
    {
        var ours = TestTeamFactory.CreateWithBench("Us", 75);
        ours.Instructions.Tempo = InstructionLevel.High;
        var theirs = TestTeamFactory.CreateWithBench("Them", 75);
        var before = Snapshot(ours).Concat(Snapshot(theirs)).ToList();

        ScoutAdvice.Advise(ours, theirs, userIsHome: true, seed: 5);

        Assert.Equal(before, Snapshot(ours).Concat(Snapshot(theirs)).ToList());
        Assert.Equal(InstructionLevel.High, ours.Instructions.Tempo);
        Assert.Equal(InstructionLevel.Normal, ours.Instructions.Width);
    }

    private static IEnumerable<string> Snapshot(Team team) =>
        team.Players.Select(p => $"{p.Id}:{p.Condition}:{p.IsStarter}:{p.LineupSlot}:{p.MatchesInjured}:{p.MatchesSuspended}:{p.YellowCards}:{p.Morale}:{p.Form}");
}
