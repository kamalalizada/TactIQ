using Microsoft.EntityFrameworkCore;
using TactIQ.Application.News;
using TactIQ.Application.Scouting;
using TactIQ.Application.Seasons;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>The estimate a manager sees of a player nobody has watched for him.</summary>
public class ScoutingEstimateTests
{
    [Fact]
    public void TheEstimateIsCloseAndTheSameEveryTime()
    {
        for (var i = 0; i < 500; i++)
        {
            var player = new Player { Id = Guid.NewGuid(), Overall = 75, Pace = 80, Reflexes = 0 };

            var guess = Scouting.Scouting.Overall(player);
            Assert.InRange(guess, 75 - Scouting.Scouting.OverallError, 75 + Scouting.Scouting.OverallError);
            Assert.Equal(guess, Scouting.Scouting.Overall(player));

            Assert.InRange(Scouting.Scouting.Attribute(player, 80, 1), 74, 86);
            Assert.Equal(0, Scouting.Scouting.Attribute(player, player.Reflexes, 10));
        }
    }

    [Fact]
    public void TheErrorsAreSpreadNotAllOneWay()
    {
        var offsets = Enumerable.Range(0, 900)
            .Select(_ => Scouting.Scouting.Offset(Guid.NewGuid(), 0, Scouting.Scouting.OverallError))
            .ToList();

        Assert.Equal(9, offsets.Distinct().Count());
        Assert.InRange(offsets.Average(), -0.5, 0.5);
    }
}

/// <summary>Who the manager knows, and what a scout changes.</summary>
public class ScoutingLensTests
{
    /// <summary>The manager's club and a league rival in England, and a club in Spain.</summary>
    private sealed class World : IDisposable
    {
        public TestDbContext Db { get; } = TestDbContext.Create();
        public Season Season { get; }
        public Team Mine { get; }
        public Team Rival { get; }
        public Team Abroad { get; }

        public World(GameMode mode = GameMode.ManagerMode)
        {
            Season = new Season
            {
                Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow,
                GameMode = mode, CurrentWeek = 4, Year = 1
            };
            Mine = Club("Mine", "England", 75);
            Rival = Club("Rival", "England", 74);
            Abroad = Club("Abroad", "Spain", 80);
            Season.UserTeamId = Mine.Id;

            Db.Seasons.Add(Season);
            Db.Teams.AddRange(Mine, Rival, Abroad);
            Db.Competitions.Add(new Competition
            {
                Id = Guid.NewGuid(), SeasonId = Season.Id, Name = "Premier League", Country = "England",
                Kind = CompetitionKind.League, TeamCount = 20
            });
            Db.SaveChanges();
        }

        private Team Club(string name, string country, int rating)
        {
            var club = TestTeamFactory.CreateWithBench(name, rating);
            club.SeasonId = Season.Id;
            club.Country = country;
            club.Budget = 10_000_000m;
            return club;
        }

        /// <summary>A player abroad whose estimate is off, so a test can tell the two apart.</summary>
        public Player MisjudgedAbroad() =>
            Abroad.Players.First(p => Scouting.Scouting.Overall(p) != p.Overall);

        public void Dispose() => Db.Dispose();
    }

    [Fact]
    public async Task HeKnowsHisOwnLeagueAndGuessesAtTheRest()
    {
        using var world = new World();
        var lens = await ScoutingLens.ForAsync(world.Db, world.Season, default);

        Assert.True(lens.Knows(world.Mine.Players[0], world.Mine));
        Assert.True(lens.Knows(world.Rival.Players[0], world.Rival));

        var stranger = world.MisjudgedAbroad();
        Assert.False(lens.Knows(stranger, world.Abroad));

        var seen = lens.Show(stranger, world.Abroad);
        Assert.True(seen.IsEstimate);
        Assert.Equal(Scouting.Scouting.Overall(stranger), seen.Overall);
        Assert.NotEqual(stranger.Overall, seen.Overall);
    }

    [Fact]
    public async Task GodModeHidesNothing()
    {
        using var world = new World(GameMode.GodMode);
        var lens = await ScoutingLens.ForAsync(world.Db, world.Season, default);
        var stranger = world.MisjudgedAbroad();

        Assert.Equal(stranger.Overall, lens.Show(stranger, world.Abroad).Overall);
        Assert.False(lens.Show(stranger, world.Abroad).IsEstimate);
    }

    [Fact]
    public async Task AScoutReportsTheWeekAfterNextAndCostsMoney()
    {
        using var world = new World();
        var stranger = world.MisjudgedAbroad();
        var service = new ScoutingService(world.Db);

        var sent = await service.SendAsync("u", world.Season.Id, stranger.Id);

        Assert.Equal(5, sent.DueWeek);
        Assert.Equal(10_000_000m - Scouting.Scouting.Cost, (await world.Db.Teams.SingleAsync(t => t.Id == world.Mine.Id)).Budget);

        var waiting = await ScoutingLens.ForAsync(world.Db, world.Season, default);
        Assert.False(waiting.Knows(stranger, world.Abroad));
        Assert.Equal(5, waiting.DueWeek(stranger.Id));

        world.Season.CurrentWeek = 5;
        var ready = await ScoutingLens.ForAsync(world.Db, world.Season, default);
        Assert.True(ready.Knows(stranger, world.Abroad));
        Assert.Equal(stranger.Overall, ready.Show(stranger, world.Abroad).Overall);

        // A report holds for the rest of the save.
        world.Season.Year = 2;
        world.Season.CurrentWeek = 0;
        Assert.True((await ScoutingLens.ForAsync(world.Db, world.Season, default)).Knows(stranger, world.Abroad));
    }

    [Fact]
    public async Task OnlyThreeReportsCanBeOnTheirWayAndAKnownPlayerNeedsNone()
    {
        using var world = new World();
        var service = new ScoutingService(world.Db);
        var strangers = world.Abroad.Players.Take(4).ToList();

        for (var i = 0; i < Scouting.Scouting.MaxPending; i++)
            await service.SendAsync("u", world.Season.Id, strangers[i].Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SendAsync("u", world.Season.Id, strangers[3].Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SendAsync("u", world.Season.Id, world.Rival.Players[0].Id));

        var overview = await service.GetAsync("u", world.Season.Id);
        Assert.Equal(3, overview.Pending);
        Assert.All(overview.Reports, r => Assert.Null(r.Overall));
    }

    [Fact]
    public async Task TheMarketAndTheTeamListShowTheEstimate()
    {
        using var world = new World();
        var stranger = world.MisjudgedAbroad();

        var market = await new TransferService(world.Db).SearchMarketAsync(
            "u", world.Season.Id, new MarketQuery { Search = stranger.Name, Take = 50 });
        var listed = Assert.Single(market, p => p.Id == stranger.Id);
        Assert.True(listed.IsEstimate);
        Assert.Equal(Scouting.Scouting.Overall(stranger), listed.Overall);

        var rival = world.Rival.Players[0];
        var rivalListed = (await new TransferService(world.Db).SearchMarketAsync(
            "u", world.Season.Id, new MarketQuery { Search = rival.Name, Take = 50 })).Single(p => p.Id == rival.Id);
        Assert.False(rivalListed.IsEstimate);
        Assert.Equal(rival.Overall, rivalListed.Overall);
    }

    [Fact]
    public async Task AReportThatCameInIsNews()
    {
        using var world = new World();
        var stranger = world.MisjudgedAbroad();
        await new ScoutingService(world.Db).SendAsync("u", world.Season.Id, stranger.Id);

        world.Season.CurrentWeek = 5;
        await world.Db.SaveChangesAsync();
        await new Newsroom(world.Db, new StandingsCalculator())
            .WriteWeekAsync(world.Season, 38, Newsroom.Take(world.Season));

        var item = await world.Db.NewsItems.SingleAsync(n => n.Kind == NewsKind.Scouting);
        Assert.Equal($"Skaut hesabatı: {stranger.Name}", item.Headline);
        Assert.Contains($"Reytinqi {stranger.Overall}", item.Body);
    }
}
