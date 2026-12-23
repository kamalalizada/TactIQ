using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The league's team of the season: a 4-3-3 of the best average match
/// ratings, each in his own line, kept with the year's record.
/// </summary>
public class TeamOfSeasonTests
{
    private static Match Rated(IEnumerable<(Player Player, double Rating)> lines) => new()
    {
        Id = Guid.NewGuid(),
        IsPlayed = true,
        StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(
            new TeamStatLine(), new TeamStatLine(),
            lines.Select(l => new PlayerStatLine
            {
                PlayerId = l.Player.Id, TeamId = l.Player.TeamId, Minutes = 90, Rating = l.Rating
            }).ToList(),
            null))
    };

    [Fact]
    public void EachLineTakesItsBestAndAShortLineIsLeftShort()
    {
        var club = new Team { Id = Guid.NewGuid(), Name = "A" };
        Player Add(string name, Position position)
        {
            var p = new Player { Id = Guid.NewGuid(), TeamId = club.Id, Name = name, Age = 25, Position = position };
            club.Players.Add(p);
            return p;
        }

        var ratings = new List<(Player, double)>
        {
            (Add("Keeper", Position.GK), 7.0), (Add("Second Keeper", Position.GK), 6.5)
        };
        for (var i = 0; i < 5; i++) ratings.Add((Add($"Back {i}", Position.DEF), 7.0 + i / 10.0));
        for (var i = 0; i < 2; i++) ratings.Add((Add($"Mid {i}", Position.MID), 7.0));
        for (var i = 0; i < 4; i++) ratings.Add((Add($"Forward {i}", Position.FWD), 6.0 + i / 10.0));

        var awards = SeasonAwards.Pick(Enumerable.Range(0, 4).Select(_ => Rated(ratings)).ToList(), [club], rounds: 4);
        var eleven = awards.Eleven!;

        Assert.Equal(["Keeper"], eleven.Where(s => s.Position == Position.GK).Select(s => s.Player.Name));
        Assert.Equal(["Back 4", "Back 3", "Back 2", "Back 1"], eleven.Where(s => s.Position == Position.DEF).Select(s => s.Player.Name));
        Assert.Equal(2, eleven.Count(s => s.Position == Position.MID));
        Assert.Equal(["Forward 3", "Forward 2", "Forward 1"], eleven.Where(s => s.Position == Position.FWD).Select(s => s.Player.Name));
        Assert.Equal(10, eleven.Count);
    }

    [Fact]
    public void APlayerSoldSinceIsNamedWithTheClubHePlayedFor()
    {
        var seller = new Team { Id = Guid.NewGuid(), Name = "Seller" };
        var buyer = new Team { Id = Guid.NewGuid(), Name = "Buyer" };
        var keeper = new Player { Id = Guid.NewGuid(), TeamId = buyer.Id, Name = "Moved", Age = 27, Position = Position.GK };
        buyer.Players.Add(keeper);

        // Rated for the seller all season; he belongs to the buyer now.
        var matches = Enumerable.Range(0, 4).Select(_ => new Match
        {
            Id = Guid.NewGuid(), IsPlayed = true,
            StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(new TeamStatLine(), new TeamStatLine(),
                [new PlayerStatLine { PlayerId = keeper.Id, TeamId = seller.Id, Minutes = 90, Rating = 7.5 }], null))
        }).ToList();

        var awards = SeasonAwards.Pick(matches, [seller, buyer], rounds: 4);

        Assert.Equal("Seller", awards.Best!.TeamName);
        Assert.Equal("Seller", Assert.Single(awards.Eleven!).Player.TeamName);
    }

    [Fact]
    public void TheElevenSurvivesTheJsonAndBadJsonReadsAsNone()
    {
        var winner = new SeasonAwards.Winner(Guid.NewGuid(), "Ödegaard", "Arsenal", 7.81, 30);
        var json = TeamOfSeason.Write([new SeasonAwards.Selected(winner, Position.MID)]);

        var read = Assert.Single(TeamOfSeason.Read(json)!);
        Assert.Equal(new TeamOfSeasonPlayerDto("Ödegaard", "Arsenal", Position.MID, 7.81), read);
        Assert.Null(TeamOfSeason.Write([]));
        Assert.Null(TeamOfSeason.Read("not json"));
        Assert.Null(TeamOfSeason.Read(null));
    }

    [Fact]
    public async Task TheRolloverKeepsTheElevenAndTheNewsNamesTheManagersPlayers()
    {
        using var world = new CareerWorld();
        var ours = world.Clubs[0].Players.First(p => p.Position == Position.FWD);

        foreach (var match in await world.Db.Matches.Where(m => m.CompetitionId == world.League.Id).ToListAsync())
            match.StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(
                new TeamStatLine(), new TeamStatLine(),
                [new PlayerStatLine { PlayerId = ours.Id, TeamId = ours.TeamId, Minutes = 90, Rating = 8.0 }],
                null));
        await world.Db.SaveChangesAsync();

        await world.Service.AdvanceAsync(CareerWorld.UserId, world.Season.Id);

        var record = await world.Db.SeasonRecords.SingleAsync(r => r.Kind == CompetitionKind.League);
        var picked = Assert.Single(TeamOfSeason.Read(record.TeamOfSeasonJson)!);
        Assert.Equal((ours.Name, Position.FWD), (picked.Name, picked.Position));

        var news = await world.Db.NewsItems.SingleAsync(n => n.Headline.EndsWith("mövsümün 11-i"));
        Assert.EndsWith($"Sizin oyunçularınız: {ours.Name}.", news.Body);

        var career = await world.Service.GetAsync(CareerWorld.UserId, world.Season.Id);
        Assert.Contains(career.History, y => y.TeamOfSeason is { Count: 1 });
    }
}
