using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Seasons;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Statistics;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

public class LeagueCalendarTests
{
    [Fact]
    public void TheLongestLeaguePlaysEveryWeek()
    {
        Assert.Equal(Enumerable.Range(1, 46), Enumerable.Range(1, 46).Select(r => LeagueCalendar.WeekOf(r, 46, 46)));
    }

    [Theory]
    [InlineData(38)]
    [InlineData(34)]
    [InlineData(22)]
    public void AShorterLeagueStartsInWeekOneEndsInTheLastAndRestsEvenly(int rounds)
    {
        var weeks = Enumerable.Range(1, rounds).Select(r => LeagueCalendar.WeekOf(r, rounds, 46)).ToList();

        Assert.Equal(1, weeks[0]);
        Assert.Equal(46, weeks[^1]);
        Assert.Equal(rounds, weeks.Distinct().Count());

        // At most two free weeks in a row, so no club goes a month without a match.
        var gaps = weeks.Zip(weeks.Skip(1), (a, b) => b - a).ToList();
        Assert.All(gaps, gap => Assert.InRange(gap, 1, 3));
    }

    [Fact]
    public void ARoundsWeekIsReadFromTheLeaguesOwnFixtures()
    {
        int[] weeks = [1, 1, 2, 2, 4, 4, 5, 5];

        Assert.Equal(4, LeagueCalendar.WeekOfRound(weeks, 3));
        // An old save drawn before rounds were spread: the round is the week.
        Assert.Equal(3, LeagueCalendar.WeekOfRound([1, 2, 3, 4], 3));
        Assert.Equal(9, LeagueCalendar.WeekOfRound(weeks, 9));
    }

    [Fact]
    public async Task EveryLeagueEndsInTheSeasonsLastWeekAndAShortOneRestsOnTheWay()
    {
        var db = TestDbContext.Create();
        var service = new SeasonService(
            db, new RoundRobinScheduleGenerator(), new TeamFactory(new Random(5)),
            new MatchEngine(new Random(6)), new StandingsCalculator(), new StatisticsCalculator());
        var summary = await service.CreateAsync("manager-1", new CreateSeasonRequest("Təqvim", GameMode.GodMode, null));

        var leagues = await db.Competitions.AsNoTracking()
            .Where(c => c.SeasonId == summary.Id && c.Kind == CompetitionKind.League).ToListAsync();
        var weeks = await db.Matches.AsNoTracking()
            .Where(m => m.Competition.SeasonId == summary.Id && m.Competition.Kind == CompetitionKind.League)
            .GroupBy(m => m.CompetitionId)
            .Select(g => new { g.Key, First = g.Min(m => m.WeekNumber), Last = g.Max(m => m.WeekNumber) })
            .ToListAsync();

        Assert.All(weeks, w => Assert.Equal((1, 46), (w.First, w.Last)));

        // The Premier League's fourth round falls in week 5; the Championship plays every week.
        for (var i = 0; i < 4; i++)
            await service.SimulateAllLeaguesAsync("manager-1", summary.Id, includeUserMatch: true);

        var premierId = leagues.Single(l => l.Name == "Premier League").Id;
        var championshipId = leagues.Single(l => l.Name == "Championship").Id;
        var premier = await db.Competitions.AsNoTracking().SingleAsync(c => c.Id == premierId);
        var championship = await db.Competitions.AsNoTracking().SingleAsync(c => c.Id == championshipId);
        Assert.Equal(4, premier.CurrentWeek);
        Assert.Equal(5, championship.CurrentWeek);

        // Browsing the Premier League's fourth round finds it in week 5.
        var round4 = await service.GetFixturesAsync("manager-1", premier.Id, 4);
        Assert.Equal(10, round4.Count);
        Assert.All(round4, m => Assert.Equal(5, m.WeekNumber));
    }
}
