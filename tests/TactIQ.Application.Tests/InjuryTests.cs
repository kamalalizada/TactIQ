using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class InjuryRulesTests
{
    [Fact]
    public void ATiredPlayerRunsUpToFourTimesTheRiskOfAFreshOne()
    {
        var fresh = InjuryRules.StrainChance(100);

        Assert.Equal(fresh, InjuryRules.StrainChance(InjuryRules.StrainRiskFrom));
        Assert.True(InjuryRules.StrainChance(55) > fresh);
        Assert.Equal(fresh * InjuryRules.StrainRiskPeak, InjuryRules.StrainChance(40), 10);
        Assert.Equal(InjuryRules.StrainChance(40), InjuryRules.StrainChance(10));
    }

    [Theory]
    [InlineData(InjuryKind.Knock)]
    [InlineData(InjuryKind.Muscle)]
    [InlineData(InjuryKind.Ligament)]
    [InlineData(InjuryKind.Fracture)]
    public void EachKindKeepsAPlayerOutForItsOwnSpell(InjuryKind kind)
    {
        var random = new Random(7);
        var (min, max) = InjuryRules.WeeksOut(kind);
        var weeks = Enumerable.Range(0, 500).Select(_ => InjuryRules.Weeks(kind, random)).ToList();

        Assert.All(weeks, w => Assert.InRange(w, min, max));
        Assert.Contains(min, weeks);
        Assert.Contains(max, weeks);
    }

    [Fact]
    public void AChallengeMostlyLeavesAKnockAndTiredLegsAMuscleInjury()
    {
        var random = new Random(3);
        var contact = Enumerable.Range(0, 4000).Select(_ => InjuryRules.ContactKind(random)).ToList();
        var strains = Enumerable.Range(0, 4000).Select(_ => InjuryRules.StrainKind(random)).ToList();

        Assert.InRange(contact.Count(k => k == InjuryKind.Knock) / 4000.0, 0.50, 0.60);
        Assert.InRange(strains.Count(k => k == InjuryKind.Muscle) / 4000.0, 0.70, 0.80);
        Assert.DoesNotContain(InjuryKind.Fracture, strains);
    }
}

public class InjuryAftermathTests
{
    private static Player Player() => new()
    {
        Id = Guid.NewGuid(), Name = "Test", Position = Position.MID, Overall = 75, Age = 25, Condition = 90
    };

    [Fact]
    public void AnInjuryKeepsItsKindAndAMatchingSpell()
    {
        var player = Player();

        SquadAftermath.Apply([player], [new PlayerAftermath(player.Id, 80, true, false, 0, 60, 6.5, InjuryKind.Ligament)]);

        Assert.Equal(InjuryKind.Ligament, player.Injury);
        Assert.InRange(player.MatchesInjured, 5, 12);
    }

    [Fact]
    public void ABackFromInjuryPlayerHasToPlayHimselfBackIn()
    {
        var player = Player();
        player.Injury = InjuryKind.Muscle;
        player.MatchesInjured = 1;
        player.Form = 7.8;

        SquadAftermath.TickWeek([player]);

        Assert.Equal(0, player.MatchesInjured);
        Assert.Equal(InjuryKind.None, player.Injury);
        Assert.Equal(InjuryRules.ReturnFormCap, player.Form);
    }

    [Fact]
    public async Task ALongInjuryCarriesWhatIsLeftOfItIntoTheNewSeason()
    {
        using var world = new CareerWorld();
        var starters = world.Clubs[0].Players.Where(p => p.IsStarter && p.Position != Position.GK).Take(2).ToList();
        starters[0].Injury = InjuryKind.Fracture;
        starters[0].MatchesInjured = 14;
        starters[1].Injury = InjuryKind.Muscle;
        starters[1].MatchesInjured = 3;
        await world.Db.SaveChangesAsync();

        await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        var long_ = await world.Db.Players.SingleAsync(p => p.Id == starters[0].Id);
        var short_ = await world.Db.Players.SingleAsync(p => p.Id == starters[1].Id);
        Assert.Equal(14 - InjuryRules.SummerWeeks, long_.MatchesInjured);
        Assert.Equal(InjuryKind.Fracture, long_.Injury);
        Assert.Equal(0, short_.MatchesInjured);
        Assert.Equal(InjuryKind.None, short_.Injury);
    }
}

public class FatigueInjuryTests
{
    private const int Sample = 600;

    private static double InjuriesPerMatch(int condition)
    {
        var engine = new MatchEngine(new Random(99));
        var total = 0;

        for (var i = 0; i < Sample; i++)
        {
            var home = TestTeamFactory.CreateWithBench("Home", 75);
            var away = TestTeamFactory.CreateWithBench("Away", 75);
            foreach (var player in home.Players.Concat(away.Players))
                player.Condition = condition;

            total += engine.SimulateInstant(home, away).Events.Count(e => e.EventType == MatchEventType.Injury);
        }

        return total / (double)Sample;
    }

    [Fact]
    public void ATiredSideLosesMorePlayersToInjury()
    {
        var fresh = InjuriesPerMatch(100);
        var tired = InjuriesPerMatch(45);

        // Fresh legs: about 0.4 injuries a match, two sides together.
        Assert.InRange(fresh, 0.25, 0.60);
        Assert.True(tired > fresh * 1.4, $"tired {tired:F3} vs fresh {fresh:F3}");
    }
}
