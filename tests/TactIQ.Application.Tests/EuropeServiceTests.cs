using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Europe;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Seasons;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Statistics;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// A whole season with every playable league, played the way the dashboard
/// plays it: one week of every league at a time, the manager's matches
/// included.
/// </summary>
public sealed class EuropeSeasonFixture : IAsyncLifetime
{
    public const string UserId = "manager-1";

    internal TestDbContext Db { get; } = TestDbContext.Create();
    public SeasonService Service { get; private set; } = null!;
    public Guid SeasonId { get; private set; }
    public int WeeksPlayed { get; private set; }
    public int LowestCondition { get; private set; } = 100;
    public int HighestCondition { get; private set; }

    public async Task InitializeAsync()
    {
        Service = new SeasonService(
            Db,
            new RoundRobinScheduleGenerator(),
            new TeamFactory(new Random(11)),
            new MatchEngine(new Random(12)),
            new StandingsCalculator(),
            new StatisticsCalculator());

        var summary = await Service.CreateAsync(UserId, new CreateSeasonRequest("Europe", GameMode.GodMode, null));
        SeasonId = summary.Id;
    }

    public async Task PlayToTheEndAsync()
    {
        if (WeeksPlayed > 0)
            return;

        for (var guard = 0; guard < 60; guard++)
        {
            var competitions = await Db.Competitions.AsNoTracking().Where(c => c.SeasonId == SeasonId).ToListAsync();
            if (competitions.All(c => c.IsFinished))
                return;

            await Service.SimulateAllLeaguesAsync(UserId, SeasonId, includeUserMatch: true);
            WeeksPlayed++;

            var conditions = await Db.Players.AsNoTracking().Select(p => p.Condition).ToListAsync();
            LowestCondition = Math.Min(LowestCondition, conditions.Min());
            HighestCondition = Math.Max(HighestCondition, conditions.Max());
        }
    }

    public Task DisposeAsync()
    {
        Db.Dispose();
        return Task.CompletedTask;
    }
}

public class EuropeServiceTests(EuropeSeasonFixture world) : IClassFixture<EuropeSeasonFixture>
{
    /// <summary>The Europa and Conference leagues grow with the number of leagues in the save.</summary>
    private async Task<int[]> ExpectedSizesAsync()
    {
        var leagues = await world.Db.Competitions.CountAsync(c => c.SeasonId == world.SeasonId && c.Kind == CompetitionKind.League);
        return EuropeService.Kinds.Select(k => EuropeanAllocation.Size(k, leagues)).ToArray();
    }

    [Fact]
    public async Task ANewSeasonDrawsAllThreeCompetitions()
    {
        var europe = await world.Db.Competitions
            .AsNoTracking()
            .Include(c => c.Entries)
            .Where(c => c.SeasonId == world.SeasonId && c.Kind != CompetitionKind.League)
            .OrderBy(c => c.Kind)
            .ToListAsync();

        Assert.Equal([CompetitionKind.ChampionsLeague, CompetitionKind.EuropaLeague, CompetitionKind.ConferenceLeague],
            europe.Select(c => c.Kind));
        Assert.Equal(await ExpectedSizesAsync(), europe.Select(c => c.Entries.Count));

        foreach (var competition in europe)
        {
            var phase = await world.Db.Matches.AsNoTracking()
                .Where(m => m.CompetitionId == competition.Id && m.Round == CupRound.LeaguePhase)
                .ToListAsync();

            Assert.Equal(competition.Entries.Count * EuropeService.MatchdaysOf(competition.Kind) / 2, phase.Count);
            Assert.All(phase, m => Assert.Contains(m.Day, SeasonCalendar.DaysOf(competition.Kind)));
            Assert.All(phase, m => Assert.InRange(m.WeekNumber, 3, 17));
        }
    }

    [Fact]
    public async Task NoClubIsInTwoEuropeanCompetitions()
    {
        var entrants = await world.Db.CompetitionEntries.AsNoTracking()
            .Where(e => e.Competition.SeasonId == world.SeasonId && e.Competition.Kind != CompetitionKind.League)
            .Select(e => e.TeamId)
            .ToListAsync();

        Assert.Equal(entrants.Count, entrants.Distinct().Count());
    }

    [Fact]
    public async Task ASeasonPlayedThroughCrownsAWinnerInEachCompetition()
    {
        await world.PlayToTheEndAsync();

        var europe = await world.Db.Competitions.AsNoTracking()
            .Where(c => c.SeasonId == world.SeasonId && c.Kind != CompetitionKind.League)
            .ToListAsync();

        Assert.All(europe, c => Assert.NotNull(c.WinnerTeamId));

        var length = await new EuropeService(world.Db, new MatchEngine(), new StandingsCalculator())
            .SeasonLengthAsync(world.SeasonId, default);

        Assert.Equal(length, world.WeeksPlayed);

        foreach (var competition in europe)
        {
            var finals = await world.Db.Matches.AsNoTracking()
                .Where(m => m.CompetitionId == competition.Id && m.Round == CupRound.Final)
                .ToListAsync();

            var final = Assert.Single(finals);
            Assert.Equal(length, final.WeekNumber);
            Assert.True(final.IsPlayed);
        }

        Assert.False(await world.Db.Matches.AnyAsync(m => m.Competition.SeasonId == world.SeasonId && !m.IsPlayed));
    }

    [Fact]
    public async Task ConditionStaysBetweenEmptyAndFull()
    {
        await world.PlayToTheEndAsync();

        Assert.InRange(world.LowestCondition, 0, 100);
        Assert.InRange(world.HighestCondition, 0, 100);
    }

    [Fact]
    public async Task TheOverviewShowsEachCompetitionsTableAndMatches()
    {
        var europe = new EuropeService(world.Db, new MatchEngine(), new StandingsCalculator());

        var overview = await europe.GetOverviewAsync(EuropeSeasonFixture.UserId, world.SeasonId);

        Assert.Equal([CompetitionKind.ChampionsLeague, CompetitionKind.EuropaLeague, CompetitionKind.ConferenceLeague],
            overview.Select(o => o.Kind));
        var sizes = await ExpectedSizesAsync();
        Assert.Equal(sizes, overview.Select(o => o.Table.Count));
        Assert.Equal(sizes.Select(KnockoutBracket.DirectPlaces), overview.Select(o => o.DirectPlaces));
        Assert.Equal(sizes.Select(KnockoutBracket.LastPlayoffPlace), overview.Select(o => o.LastPlayoffPlace));
        Assert.All(overview, o => Assert.All(o.Matches, m => Assert.InRange(m.Day, 2, 4)));
        Assert.All(overview, o => Assert.Equal(Enumerable.Range(1, o.Table.Count), o.Table.Select(r => r.Rank)));
    }

    [Fact]
    public async Task AnotherManagersSeasonIsNotFound()
    {
        var europe = new EuropeService(world.Db, new MatchEngine(), new StandingsCalculator());

        await Assert.ThrowsAsync<KeyNotFoundException>(() => europe.GetOverviewAsync("someone-else", world.SeasonId));
    }

    [Fact]
    public async Task OneLeagueCannotMoveOnAloneWhileEuropeSharesTheWeek()
    {
        var league = await world.Db.Competitions.AsNoTracking()
            .FirstAsync(c => c.SeasonId == world.SeasonId && c.Kind == CompetitionKind.League);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            world.Service.SimulateWeekAsync(EuropeSeasonFixture.UserId, league.Id));
    }
}
