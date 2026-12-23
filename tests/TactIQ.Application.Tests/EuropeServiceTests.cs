using Microsoft.EntityFrameworkCore;
using TactIQ.Application.DomesticCups;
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

    /// <summary>Players of a club with no match in a week, and how many of them rested the wrong amount.</summary>
    public int RestingPlayersChecked { get; private set; }
    public int RestingPlayersWrong { get; private set; }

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

            // A club with no match at all this week rests through every day of it.
            var week = WeeksPlayed + 1;
            var playing = (await Db.Matches.AsNoTracking()
                    .Where(m => m.Competition.SeasonId == SeasonId && m.WeekNumber == week)
                    .Select(m => new { m.HomeTeamId, m.AwayTeamId })
                    .ToListAsync())
                .SelectMany(m => new[] { m.HomeTeamId, m.AwayTeamId })
                .ToHashSet();
            var resting = await Db.Players.AsNoTracking()
                .Where(p => !playing.Contains(p.TeamId))
                .ToDictionaryAsync(p => p.Id, p => (p.Condition, p.TeamId));
            // Each club rests at its own fitness coach's pace.
            var fitness = await Db.Teams.AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.FitnessStaff);

            await Service.SimulateAllLeaguesAsync(UserId, SeasonId, includeUserMatch: true);
            WeeksPlayed++;

            int Rested((int Condition, Guid TeamId) before) => SeasonCalendar.EuropeDays.Append(SeasonCalendar.LeagueDay)
                .Aggregate(before.Condition, (c, day) =>
                    SquadAftermath.Recovered(c, SeasonCalendar.RestDaysBefore(day), fitness[before.TeamId]));
            var after = await Db.Players.AsNoTracking()
                .Where(p => resting.Keys.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Condition);
            RestingPlayersChecked += after.Count;
            RestingPlayersWrong += after.Count(p => p.Value != Rested(resting[p.Key]));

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
            .Where(c => c.SeasonId == world.SeasonId && EuropeService.Kinds.Contains(c.Kind))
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
            .Where(e => e.Competition.SeasonId == world.SeasonId && EuropeService.Kinds.Contains(e.Competition.Kind))
            .Select(e => e.TeamId)
            .ToListAsync();

        Assert.Equal(entrants.Count, entrants.Distinct().Count());
    }

    [Fact]
    public async Task ASeasonPlayedThroughCrownsAWinnerInEachCompetition()
    {
        await world.PlayToTheEndAsync();

        var europe = await world.Db.Competitions.AsNoTracking()
            .Where(c => c.SeasonId == world.SeasonId && EuropeService.Kinds.Contains(c.Kind))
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
    public async Task AClubWithNoMatchInAWeekGetsEveryDaysRest()
    {
        await world.PlayToTheEndAsync();

        // Leagues have free weeks, so some clubs sit a whole week out.
        Assert.True(world.RestingPlayersChecked > 0);
        Assert.Equal(0, world.RestingPlayersWrong);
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

/// <summary>Every country's cup, played through the same season as Europe.</summary>
public class DomesticCupSeasonTests(EuropeSeasonFixture world) : IClassFixture<EuropeSeasonFixture>
{
    [Fact]
    public async Task EveryCupIsPlayedToAWinnerOnItsOwnMidweekDays()
    {
        await world.PlayToTheEndAsync();

        var cups = await world.Db.Competitions.AsNoTracking().Include(c => c.Entries)
            .Where(c => c.SeasonId == world.SeasonId && c.Kind == CompetitionKind.DomesticCup)
            .ToListAsync();
        Assert.NotEmpty(cups);

        foreach (var cup in cups)
        {
            Assert.NotNull(cup.WinnerTeamId);
            Assert.Equal(cup.Entries.Count - 1, cup.Entries.Count(e => e.Eliminated));
            Assert.DoesNotContain(cup.Entries, e => e.Eliminated && e.TeamId == cup.WinnerTeamId);

            var matches = await world.Db.Matches.AsNoTracking()
                .Where(m => m.CompetitionId == cup.Id).ToListAsync();

            // A knockout of single matches: one fewer than the clubs in it.
            Assert.Equal(cup.Entries.Count - 1, matches.Count);
            Assert.All(matches, m => Assert.True(m.IsPlayed));
            Assert.All(matches, m => Assert.Equal(DomesticCupFormat.Day, m.Day));

            // A draw is settled on penalties.
            Assert.All(matches.Where(m => m.HomeGoals == m.AwayGoals), m => Assert.True(m.WentToPenalties));

            var final = Assert.Single(matches, m => m.Round == CupRound.Final);
            Assert.Contains(cup.WinnerTeamId!.Value, new[] { final.HomeTeamId, final.AwayTeamId });
        }
    }

    [Fact]
    public async Task TheCupPageListsEachCupsRounds()
    {
        var cups = await new DomesticCupService(world.Db, new MatchEngine(), new StandingsCalculator())
            .GetCupsAsync(EuropeSeasonFixture.UserId, world.SeasonId);

        Assert.NotEmpty(cups);
        var england = cups.Single(c => c.Country == "England");
        Assert.Equal("FA Cup", england.Name);
        // The Premier League and the Championship: 44 clubs, so a round of 32.
        Assert.Equal(DomesticCupFormat.Rounds(20 + 24), england.Rounds.Select(r => r.Round));
        Assert.NotEmpty(england.Rounds[0].Matches);
    }
}
