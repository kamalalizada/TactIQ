using TactIQ.Application.Scheduling;
using TactIQ.Application.Seasons;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Statistics;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>A club's page lists its matches in every competition, in the order they fall.</summary>
public class TeamMatchesTests
{
    [Fact]
    public async Task EveryCompetitionInDateOrderAndNobodyElses()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow };
        var club = TestTeamFactory.CreateWithBench("Club", 75);
        var rival = TestTeamFactory.CreateWithBench("Rival", 75);
        var other = TestTeamFactory.CreateWithBench("Other", 75);
        club.SeasonId = rival.SeasonId = other.SeasonId = season.Id;
        var league = new Competition { Id = Guid.NewGuid(), SeasonId = season.Id, Name = "Liqa", Kind = CompetitionKind.League };
        var europe = new Competition { Id = Guid.NewGuid(), SeasonId = season.Id, Name = "Çempionlar Liqası", Kind = CompetitionKind.ChampionsLeague };

        Match Game(Competition c, int week, int day, Team home, Team away, bool played) => new()
        {
            Id = Guid.NewGuid(), CompetitionId = c.Id, WeekNumber = week, Day = day,
            HomeTeamId = home.Id, AwayTeamId = away.Id, IsPlayed = played, HomeGoals = played ? 2 : 0,
        };

        var saturday = Game(league, 1, 6, club, rival, true);
        var tuesday = Game(europe, 2, 2, rival, club, true);
        var nextSaturday = Game(league, 2, 6, other, club, false);
        var notOurs = Game(league, 1, 6, other, rival, true);

        db.Seasons.Add(season);
        db.Teams.AddRange(club, rival, other);
        db.Competitions.AddRange(league, europe);
        db.Matches.AddRange(nextSaturday, notOurs, tuesday, saturday);
        await db.SaveChangesAsync();

        var service = new SeasonService(
            db, new RoundRobinScheduleGenerator(), new TeamFactory(new Random(1)),
            new MatchEngine(new Random(1)), new StandingsCalculator(), new StatisticsCalculator());

        var matches = await service.GetTeamMatchesAsync("u", season.Id, club.Id);

        Assert.Equal([saturday.Id, tuesday.Id, nextSaturday.Id], matches.Select(m => m.Id));
        Assert.Equal("Çempionlar Liqası", matches[1].CompetitionName);
        Assert.False(matches[2].IsPlayed);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetTeamMatchesAsync("someone else", season.Id, club.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetTeamMatchesAsync("u", season.Id, Guid.NewGuid()));
    }
}
