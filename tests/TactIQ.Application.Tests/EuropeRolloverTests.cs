using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Cup;
using TactIQ.Application.Europe;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Seasons;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Statistics;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class EuropeRolloverTests
{
    private const string UserId = "manager-1";

    private static async Task<(TestDbContext Db, Guid SeasonId)> NewSeasonAsync()
    {
        var db = TestDbContext.Create();
        var service = new SeasonService(
            db, new RoundRobinScheduleGenerator(), new TeamFactory(new Random(5)),
            new MatchEngine(new Random(6)), new StandingsCalculator(), new StatisticsCalculator());

        var summary = await service.CreateAsync(UserId, new CreateSeasonRequest("Rollover", GameMode.GodMode, null));
        return (db, summary.Id);
    }

    /// <summary>
    /// Finishes every competition by hand, quicker than playing it: random
    /// scores in the leagues, and a winner named in each European one.
    /// </summary>
    private static async Task FinishAsync(TestDbContext db, Guid seasonId)
    {
        var random = new Random(9);

        foreach (var match in await db.Matches.Where(m => m.Competition.SeasonId == seasonId).ToListAsync())
        {
            match.HomeGoals = random.Next(4);
            match.AwayGoals = random.Next(4);
            match.IsPlayed = true;
        }

        foreach (var competition in await db.Competitions.Include(c => c.Entries).Where(c => c.SeasonId == seasonId).ToListAsync())
        {
            if (competition.Kind == CompetitionKind.League)
                competition.CurrentWeek = competition.TotalWeeks + 1;
            else
                competition.WinnerTeamId = competition.Entries[0].TeamId;
        }

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task NextSeasonsEuropeGoesByThisSeasonsTables()
    {
        var (db, seasonId) = await NewSeasonAsync();
        await FinishAsync(db, seasonId);

        var table = new StandingsCalculator();
        var leagues = await db.Competitions.AsNoTracking().Include(c => c.Entries)
            .Where(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.League && c.Division == 1)
            .ToListAsync();

        var expected = new List<Guid>();
        foreach (var league in leagues)
        {
            var ids = league.Entries.Select(e => e.TeamId).ToList();
            var teams = await db.Teams.AsNoTracking().Where(t => ids.Contains(t.Id)).ToListAsync();
            var matches = await db.Matches.AsNoTracking().Where(m => m.CompetitionId == league.Id).ToListAsync();
            var (ucl, _, _) = EuropeanAllocation.Slots(league.Country!);

            expected.AddRange(table.Calculate(teams, matches).Take(ucl).Select(r => r.TeamId));
        }

        var season = await db.Seasons.FirstAsync(s => s.Id == seasonId);
        await new SeasonRollover(db, new RoundRobinScheduleGenerator(), table).AdvanceAsync(season, new Random(1), default);

        var europe = await db.Competitions.AsNoTracking().Include(c => c.Entries)
            .Where(c => c.SeasonId == seasonId && EuropeService.Kinds.Contains(c.Kind))
            .ToListAsync();

        Assert.Equal(3, europe.Count);
        Assert.All(europe, c => Assert.Null(c.WinnerTeamId));

        var ucl2 = europe.Single(c => c.Kind == CompetitionKind.ChampionsLeague).Entries.Select(e => e.TeamId).ToList();
        var uel2 = europe.Single(c => c.Kind == CompetitionKind.EuropaLeague).Entries.Select(e => e.TeamId).ToList();

        // Every club a table sends to the Champions League is in it, unless the
        // leagues claim more than it holds: the overflow goes to the Europa League.
        Assert.Equal(Math.Min(expected.Count, ucl2.Count), expected.Count(ucl2.Contains));
        Assert.All(expected.Where(id => !ucl2.Contains(id)), id => Assert.Contains(id, uel2));

        var fresh = await db.Matches.AsNoTracking()
            .Where(m => m.Competition.SeasonId == seasonId && m.Round == CupRound.LeaguePhase)
            .ToListAsync();
        Assert.NotEmpty(fresh);
        Assert.All(fresh, m => Assert.False(m.IsPlayed));
    }

    [Fact]
    public async Task TheManagersWeekListsTheEuropeanNightBeforeTheLeagueRound()
    {
        var (db, seasonId) = await NewSeasonAsync();

        var ucl = await db.Competitions.Include(c => c.Entries)
            .FirstAsync(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.ChampionsLeague);

        var season = await db.Seasons.FirstAsync(s => s.Id == seasonId);
        season.UserTeamId = ucl.Entries[0].TeamId;
        season.CurrentWeek = SeasonCalendar.LeaguePhaseWeek(1) - 1;
        await db.SaveChangesAsync();

        var week = await new EuropeService(db, new MatchEngine(), new StandingsCalculator())
            .GetUserWeekAsync(UserId, seasonId);

        Assert.Equal(2, week.Count);
        Assert.Equal(CompetitionKind.ChampionsLeague, week[0].Kind);
        Assert.InRange(week[0].Day, 2, 3);
        Assert.Equal(CompetitionKind.League, week[1].Kind);
        Assert.Equal(SeasonCalendar.LeagueDay, week[1].Day);
    }

    [Fact]
    public async Task TheOldCupStaysShutInASeasonWithEuropeInside()
    {
        var (db, seasonId) = await NewSeasonAsync();
        await FinishAsync(db, seasonId);

        var cup = new CupService(db, new MatchEngine(), new RoundRobinScheduleGenerator(), new StandingsCalculator());

        await Assert.ThrowsAsync<InvalidOperationException>(() => cup.StartAsync(UserId, seasonId));
        await Assert.ThrowsAsync<InvalidOperationException>(() => cup.PlayRoundAsync(UserId, seasonId));

        var bracket = await cup.GetBracketAsync(UserId, seasonId);
        Assert.False(bracket.Started);
    }
}
