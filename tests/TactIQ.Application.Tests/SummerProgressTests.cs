using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.News;
using TactIQ.Application.Seasons;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// What a summer did to a player's rating stays visible: on his card, and in
/// the feed for the manager's young players who came on.
/// </summary>
public class SummerProgressTests
{
    [Fact]
    public async Task TheRolloverKeepsEachPlayersRatingFromBeforeTheSummer()
    {
        using var world = new CareerWorld();
        var before = world.Clubs[0].Players.ToDictionary(p => p.Id, p => p.Overall);
        Assert.All(world.Clubs[0].Players, p => Assert.Null(p.ToDto().RatingChange));

        await world.Service.AdvanceAsync(CareerWorld.UserId, world.Season.Id);

        var squad = await world.Db.Players.Where(p => p.TeamId == world.Clubs[0].Id).ToListAsync();
        var stayed = squad.Where(p => before.ContainsKey(p.Id)).ToList();
        Assert.NotEmpty(stayed);
        Assert.All(stayed, p =>
        {
            Assert.Equal(before[p.Id], p.LastSeasonOverall);
            Assert.Equal(p.Overall - before[p.Id], p.ToDto().RatingChange);
        });
    }

    [Fact]
    public void OnlyTheClubsYoungPlayersWhoCameOnByTwoOrMoreAreNews()
    {
        SeasonRollover.DevelopedPlayer Moved(string name, int age, int before, int after, string club = "Mine") =>
            new(name, age, before, after, club);

        var improved = new[]
        {
            Moved("Big", 19, 60, 66),
            Moved("Small", 20, 60, 61),
            Moved("Old", 24, 70, 74),
            Moved("Elsewhere", 18, 60, 68, club: "Other"),
            Moved("A", 21, 62, 65),
            Moved("B", 22, 64, 67),
            Moved("C", 23, 66, 68),
            Moved("D", 18, 55, 57)
        };

        var risers = Newsroom.Risers(improved, "Mine");

        Assert.Equal(["Big", "B", "A", "C"], risers.Select(r => r.Name));
    }

    [Fact]
    public async Task TheFeedNamesTheYoungPlayersWhoCameOn()
    {
        using var world = new CareerWorld();
        var club = world.Clubs[0];
        var improved = new[] { new SeasonRollover.DevelopedPlayer("Rising Star", 19, 64, 69, club.Name) };

        await new News.Newsroom(world.Db, new Standings.StandingsCalculator()).WriteSummerAsync(
            world.Season, club.Id, club.Name, null, [], [], default, improved: improved);

        var item = Assert.Single(await world.Db.NewsItems.Where(n => n.Kind == NewsKind.Development).ToListAsync());
        Assert.Equal("Rising Star yay ərzində irəlilədi", item.Headline);
        Assert.Equal("Rising Star (19): 64 → 69.", item.Body);
    }
}
