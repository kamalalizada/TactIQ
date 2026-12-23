using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

/// <summary>
/// The player of the season and the best young player: the best average match
/// rating over at least half the league's rounds.
/// </summary>
public class SeasonAwardsTests
{
    private static Team Club(string name, params (string Name, int Age)[] players)
    {
        var club = new Team { Id = Guid.NewGuid(), Name = name };
        foreach (var (player, age) in players)
            club.Players.Add(new Player { Id = Guid.NewGuid(), TeamId = club.Id, Name = player, Age = age });
        return club;
    }

    /// <summary>A played match in which each named player got the given rating.</summary>
    private static Match Rated(params (Player Player, double? Rating)[] lines) => new()
    {
        Id = Guid.NewGuid(),
        IsPlayed = true,
        StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(
            new TeamStatLine(),
            new TeamStatLine(),
            lines.Select(l => new PlayerStatLine
            {
                PlayerId = l.Player.Id,
                TeamId = l.Player.TeamId,
                Minutes = l.Rating is null ? 5 : 90,
                Rating = l.Rating
            }).ToList(),
            null))
    };

    private static Player P(Team club, string name) => club.Players.Single(p => p.Name == name);

    [Fact]
    public void TheBestAverageWinsAndTheYoungAwardGoesToTheBestYoungster()
    {
        var a = Club("A", ("Veteran", 30), ("Kid", 19));
        var b = Club("B", ("Star", 26));
        var matches = Enumerable.Range(0, 4)
            .Select(_ => Rated((P(a, "Veteran"), 7.0), (P(a, "Kid"), 7.4), (P(b, "Star"), 8.1)))
            .ToList();

        var awards = SeasonAwards.Pick(matches, [a, b], rounds: 4);

        Assert.Equal("Star", awards.Best!.Name);
        Assert.Equal("B", awards.Best.TeamName);
        Assert.Equal(8.1, awards.Best.Rating);
        Assert.Equal("Kid", awards.Young!.Name);
    }

    [Fact]
    public void APlayerRatedInFewerThanHalfTheRoundsIsNotConsidered()
    {
        var a = Club("A", ("Regular", 25), ("Cameo", 25));

        // Cameo shines twice in ten rounds; Regular plays all ten.
        var matches = Enumerable.Range(0, 10)
            .Select(i => i < 2
                ? Rated((P(a, "Regular"), 6.8), (P(a, "Cameo"), 9.5))
                : Rated((P(a, "Regular"), 6.8)))
            .ToList();

        var awards = SeasonAwards.Pick(matches, [a], rounds: 10);

        Assert.Equal("Regular", awards.Best!.Name);
        Assert.Null(awards.Young);
    }

    [Fact]
    public void UnratedAppearancesAndMatchesWithoutStatisticsDoNotCount()
    {
        var a = Club("A", ("One", 22), ("Two", 22));
        var matches = new List<Match>
        {
            Rated((P(a, "One"), 7.0), (P(a, "Two"), null)),
            Rated((P(a, "One"), 7.0), (P(a, "Two"), null)),
            new() { Id = Guid.NewGuid(), IsPlayed = true, StatisticsJson = null }
        };

        var awards = SeasonAwards.Pick(matches, [a], rounds: 4);

        Assert.Equal("One", awards.Best!.Name);
        Assert.Equal(2, awards.Best.Matches);
    }

    [Fact]
    public void NoRatingsMeansNoAwards()
    {
        var a = Club("A", ("One", 20));

        var awards = SeasonAwards.Pick([], [a], rounds: 6);

        Assert.Null(awards.Best);
        Assert.Null(awards.Young);
    }

    [Fact]
    public async Task TheRolloverWritesTheAwardsAndTheSummerNewsAnnouncesThem()
    {
        using var world = new CareerWorld();
        var star = world.Clubs[0].Players.OrderBy(p => p.ShirtNumber).First(p => p.Age > SeasonAwards.YoungMaxAge);
        var kid = world.Clubs[1].Players.Where(p => p.Age <= SeasonAwards.YoungMaxAge).OrderBy(p => p.ShirtNumber).First();

        foreach (var match in await world.Db.Matches.Where(m => m.CompetitionId == world.League.Id).ToListAsync())
            match.StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(
                new TeamStatLine(), new TeamStatLine(),
                [
                    new PlayerStatLine { PlayerId = star.Id, TeamId = star.TeamId, Minutes = 90, Rating = 8.4 },
                    new PlayerStatLine { PlayerId = kid.Id, TeamId = kid.TeamId, Minutes = 90, Rating = 7.1 }
                ],
                null));

        await world.Db.SaveChangesAsync();

        await world.Service.AdvanceAsync(CareerWorld.UserId, world.Season.Id);

        var record = await world.Db.SeasonRecords.SingleAsync(r => r.Kind == CompetitionKind.League);
        Assert.Equal(star.Name, record.PlayerOfSeasonName);
        Assert.Equal(world.Clubs[0].Name, record.PlayerOfSeasonTeamName);
        Assert.Equal(8.4, record.PlayerOfSeasonRating);
        Assert.Equal(kid.Name, record.YoungPlayerName);

        var news = await world.Db.NewsItems.Where(n => n.Kind == NewsKind.Trophy).ToListAsync();
        var best = Assert.Single(news, n => n.Headline.Contains("mövsümün oyunçusu"));
        Assert.Contains("8.40", best.Body);
        Assert.Contains("Sizin oyunçunuzdur", best.Body);
        var young = Assert.Single(news, n => n.Headline.Contains("ən yaxşı gənci"));
        Assert.DoesNotContain("Sizin", young.Body);

        var career = await world.Service.GetAsync(CareerWorld.UserId, world.Season.Id);
        Assert.Equal(star.Name, career.History.Single().PlayerOfSeasonName);
    }
}
