using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Opponents;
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
/// The report before a match shows the plan the computer manager will really
/// make, and notes only what the engine really does with it.
/// </summary>
public class OpponentReportTests
{
    private const string UserId = "manager-1";

    [Theory]
    [InlineData(84, 70)]
    [InlineData(70, 84)]
    [InlineData(76, 75)]
    public void ThePlanIsTheOneTheComputerSetsAtKickOff(int theirLevel, int ourLevel)
    {
        var theirs = TestTeamFactory.CreateWithBench("Them", theirLevel);
        var ours = TestTeamFactory.CreateWithBench("Us", ourLevel);
        theirs.Players.First(p => p.IsStarter && p.Position == Position.MID).Condition = 50;

        var report = OpponentReport.Plan(theirs, opponentIsHome: false, ours);

        // The engine's own kick-off, with its random match-day form.
        var engine = new MatchEngine(new Random(4));
        var home = engine.CreateSide(ours, true, TacticalStyle.Balanced);
        var away = engine.CreateSide(theirs, false, TacticalStyle.Balanced);
        engine.HandToComputer(away, home);

        Assert.Equal(away.Style, report.Style);
        Assert.Equivalent(away.Instructions, report.Instructions);
        Assert.Equal(
            away.OnPitch.Select(p => (p.Id, p.PlayedRole)).OrderBy(x => x.Id),
            report.OnPitch.Select(p => (p.Id, p.PlayedRole)).OrderBy(x => x.Id));
    }

    [Theory]
    [InlineData(4, 5, 2, 3)]   // a Tuesday night: the three days since last Saturday
    [InlineData(4, 5, 6, 7)]   // the weekend: the whole week
    [InlineData(4, 6, 6, 14)]  // a free week in between
    [InlineData(5, 5, 6, 0)]   // the week is played; the manager's match waits for him
    public void RestIsCountedToTheDayOfTheMatch(int currentWeek, int week, int day, int days)
    {
        Assert.Equal(days, OpponentReport.RestDays(currentWeek, week, day));
    }

    [Fact]
    public void AStrongerSideIsReportedToAttackAndPress()
    {
        var theirs = TestTeamFactory.CreateWithBench("Them", 86);
        var ours = TestTeamFactory.CreateWithBench("Us", 70);
        var plan = OpponentReport.Plan(theirs, opponentIsHome: true, ours);

        var notes = OpponentReport.Notes(plan, Eleven(plan), Eleven(MatchEngine.PreviewSide(ours, false)));

        Assert.Equal(TacticalStyle.Attacking, plan.Style);
        Assert.Contains(notes, n => n.Contains("hücuma gedəcəklər"));
        Assert.Contains(notes, n => n.Contains("Presinq") && n.Contains("15%") && n.Contains("20%"));
    }

    [Fact]
    public void QuickForwardsAgainstASlowBackLineAreAWarning()
    {
        var theirs = TestTeamFactory.CreateWithBench("Them", 75);
        var ours = TestTeamFactory.CreateWithBench("Us", 75);
        foreach (var p in theirs.Players.Where(p => p.Position == Position.FWD)) p.Pace = 92;
        foreach (var p in ours.Players.Where(p => p.Position == Position.DEF)) p.Pace = 60;

        var plan = OpponentReport.Plan(theirs, opponentIsHome: true, ours);
        var notes = OpponentReport.Notes(plan, Eleven(plan), Eleven(MatchEngine.PreviewSide(ours, false)));

        Assert.Contains(notes, n => n.Contains("sürətlidir") && n.Contains("92") && n.Contains("60"));
    }

    [Fact]
    public async Task TheReportIsOnTheManagersNextMatchAndListsWhoIsMissing()
    {
        var db = TestDbContext.Create();
        var seasons = new SeasonService(
            db, new RoundRobinScheduleGenerator(), new TeamFactory(new Random(5)),
            new MatchEngine(new Random(6)), new StandingsCalculator(), new StatisticsCalculator());
        var summary = await seasons.CreateAsync(UserId, new CreateSeasonRequest("Report", GameMode.GodMode, null));
        var service = new OpponentReportService(db);

        // No club to manage, no report.
        Assert.Null(await service.GetAsync(UserId, summary.Id));

        var season = await db.Seasons.SingleAsync(s => s.Id == summary.Id);
        var club = await db.Teams.FirstAsync(t => t.SeasonId == season.Id && t.Division == 1);
        season.UserTeamId = club.Id;
        await db.SaveChangesAsync();

        var next = await db.Matches
            .Where(m => m.Competition.SeasonId == season.Id && !m.IsPlayed
                        && (m.HomeTeamId == club.Id || m.AwayTeamId == club.Id))
            .OrderBy(m => m.WeekNumber).ThenBy(m => m.Day)
            .FirstAsync();
        var opponentId = next.HomeTeamId == club.Id ? next.AwayTeamId : next.HomeTeamId;
        var injured = await db.Players.FirstAsync(p => p.TeamId == opponentId && p.IsStarter);
        injured.MatchesInjured = 3;
        await db.SaveChangesAsync();

        var report = await service.GetAsync(UserId, season.Id);

        Assert.NotNull(report);
        Assert.Equal(next.Id, report.MatchId);
        Assert.Equal(opponentId, report.TeamId);
        Assert.Equal(next.HomeTeamId == club.Id, report.UserIsHome);
        Assert.Equal(11, report.Eleven.Count);
        Assert.Contains(report.Absent, p => p.Id == injured.Id);
        Assert.DoesNotContain(report.Eleven, p => p.Player.Id == injured.Id);
        Assert.NotEmpty(report.Notes);
    }

    private static List<PlayerDto> Eleven(MatchSide side) =>
        side.OnPitch.Select(p => p.Source.ToDto()).ToList();
}
