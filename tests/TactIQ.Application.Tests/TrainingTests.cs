using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Seasons;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Statistics;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

/// <summary>
/// Light training saves legs and spares the veterans; heavy training costs
/// condition and brings the young on; normal changes nothing.
/// </summary>
public class TrainingTests
{
    private const string UserId = "manager-1";

    [Fact]
    public void AWeekOfTrainingMovesConditionAndIsCounted()
    {
        var light = new Team { Training = InstructionLevel.Low };
        var heavy = new Team { Training = InstructionLevel.High };
        var normal = new Team();
        Player Fresh(int condition) => new() { Condition = condition };

        var rested = new[] { Fresh(98), Fresh(60) };
        Training.ApplyWeek(light, rested);
        Assert.Equal([100, 64], rested.Select(p => p.Condition));
        Assert.Equal((0, 1), (light.HeavyTrainingWeeks, light.LightTrainingWeeks));

        var worked = new[] { Fresh(100), Fresh(2) };
        Training.ApplyWeek(heavy, worked);
        Assert.Equal([96, 0], worked.Select(p => p.Condition));
        Assert.Equal((1, 0), (heavy.HeavyTrainingWeeks, heavy.LightTrainingWeeks));

        var same = new[] { Fresh(70) };
        Training.ApplyWeek(normal, same);
        Assert.Equal(70, same[0].Condition);
        Assert.Equal((0, 0), (normal.HeavyTrainingWeeks, normal.LightTrainingWeeks));
    }

    [Fact]
    public void TheYearsRegimeIsWhatTheClubDidForMoreThanHalfItsWeeks()
    {
        Assert.Equal(InstructionLevel.High, Training.Regime(25, 0, 48));
        Assert.Equal(InstructionLevel.Normal, Training.Regime(24, 0, 48));
        Assert.Equal(InstructionLevel.Low, Training.Regime(0, 30, 48));
        Assert.Equal(InstructionLevel.Normal, Training.Regime(20, 20, 48));
        Assert.Equal(InstructionLevel.Normal, Training.Regime(0, 0, 0));
    }

    [Fact]
    public void HeavyTrainingBringsTheYoungOnAndWearsTheVeteransOut()
    {
        Assert.Equal(3, Training.Adjust(InstructionLevel.High, age: 20, overall: 70, delta: 2));
        // A young player near the top gains nothing from training alone.
        Assert.Equal(0, Training.Adjust(InstructionLevel.High, age: 22, overall: 89, delta: 0));
        Assert.Equal(-3, Training.Adjust(InstructionLevel.High, age: 32, overall: 80, delta: -2));
        Assert.Equal(1, Training.Adjust(InstructionLevel.High, age: 26, overall: 80, delta: 1));

        // Light training spares a declining veteran a point, but never makes him better.
        Assert.Equal(-1, Training.Adjust(InstructionLevel.Low, age: 32, overall: 80, delta: -2));
        Assert.Equal(0, Training.Adjust(InstructionLevel.Low, age: 31, overall: 80, delta: 0));
        Assert.Equal(2, Training.Adjust(InstructionLevel.Low, age: 20, overall: 70, delta: 2));

        Assert.Equal(-2, Training.Adjust(InstructionLevel.Normal, age: 32, overall: 80, delta: -2));
    }

    [Fact]
    public void ASummerAfterAYearOfHeavyTrainingAddsAPointToAYoungPlayer()
    {
        Player Youngster() => new() { Age = 19, Overall = 70, Pace = 70, Shooting = 70, Passing = 70,
            Dribbling = 70, Defending = 70, Physical = 70, SeasonAppearances = 10, MarketValue = 5_000_000 };

        var normal = Youngster();
        var trained = Youngster();
        PlayerDevelopment.Advance(normal, new Random(3));
        PlayerDevelopment.Advance(trained, new Random(3), InstructionLevel.High);

        Assert.Equal(normal.Overall + 1, trained.Overall);
    }

    [Fact]
    public async Task TheManagersClubTrainsHardForAWeekAndTheOthersDoNot()
    {
        var db = TestDbContext.Create();
        var service = new SeasonService(
            db, new RoundRobinScheduleGenerator(), new TeamFactory(new Random(5)),
            new MatchEngine(new Random(6)), new StandingsCalculator(), new StatisticsCalculator());
        var summary = await service.CreateAsync(UserId, new CreateSeasonRequest("Training", GameMode.GodMode, null));

        var season = db.Seasons.Single(s => s.Id == summary.Id);
        var club = db.Teams.First(t => t.SeasonId == season.Id);
        season.UserTeamId = club.Id;
        await db.SaveChangesAsync();

        var dto = await service.SetTrainingAsync(UserId, season.Id, InstructionLevel.High);
        Assert.Equal(InstructionLevel.High, dto.Training);

        await service.SimulateAllLeaguesAsync(UserId, season.Id, includeUserMatch: true);
        db.ChangeTracker.Clear();

        // Everyone starts fresh: the week's rest leaves them full, and a week
        // of hard work takes four off even those who did not play.
        var stored = await db.Teams.Include(t => t.Players).SingleAsync(t => t.Id == club.Id);
        Assert.Equal(1, stored.HeavyTrainingWeeks);
        Assert.Equal(100 - Training.ConditionShift, stored.Players.Max(p => p.Condition));

        var other = await db.Teams.Include(t => t.Players)
            .FirstAsync(t => t.SeasonId == season.Id && t.Id != club.Id);
        Assert.Equal(0, other.HeavyTrainingWeeks);
        Assert.Equal(100, other.Players.Max(p => p.Condition));

        // A level the game does not know is turned away, in Azerbaijani.
        var error = await Assert.ThrowsAsync<ArgumentException>(
            () => service.SetTrainingAsync(UserId, season.Id, (InstructionLevel)7));
        Assert.Contains("səviyyəsi", error.Message);
    }
}
