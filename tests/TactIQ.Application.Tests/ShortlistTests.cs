using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class ShortlistTests
{
    [Fact]
    public async Task AWatchedPlayerIsMarkedOnTheMarketAndCanBeShownAlone()
    {
        using var world = new TransferWorld();
        var watched = world.TheirPlayer(Position.MID);

        var list = await world.Service.SetShortlistedAsync(
            TransferWorld.UserId, world.Season.Id, watched.Id, shortlisted: true);
        Assert.Equal([watched.Id], list);

        var market = await world.Service.SearchMarketAsync(
            TransferWorld.UserId, world.Season.Id, new MarketQuery(Take: 100));
        Assert.True(market.Single(p => p.Id == watched.Id).IsShortlisted);
        Assert.All(market.Where(p => p.Id != watched.Id), p => Assert.False(p.IsShortlisted));

        var onlyWatched = await world.Service.SearchMarketAsync(
            TransferWorld.UserId, world.Season.Id, new MarketQuery(ShortlistOnly: true));
        Assert.Equal([watched.Id], onlyWatched.Select(p => p.Id));
    }

    [Fact]
    public async Task TakingAPlayerOffLeavesTheRest()
    {
        using var world = new TransferWorld();
        var first = world.TheirPlayer(Position.MID);
        var second = world.TheirPlayer(Position.FWD);

        await world.Service.SetShortlistedAsync(TransferWorld.UserId, world.Season.Id, first.Id, true);
        await world.Service.SetShortlistedAsync(TransferWorld.UserId, world.Season.Id, second.Id, true);
        // Adding him twice keeps one entry.
        await world.Service.SetShortlistedAsync(TransferWorld.UserId, world.Season.Id, second.Id, true);
        var list = await world.Service.SetShortlistedAsync(
            TransferWorld.UserId, world.Season.Id, first.Id, shortlisted: false);

        Assert.Equal([second.Id], list);
        Assert.Equal([second.Id], await world.Service.GetShortlistAsync(TransferWorld.UserId, world.Season.Id));
    }

    [Fact]
    public async Task OwnPlayersCannotBeWatched()
    {
        using var world = new TransferWorld();
        var own = world.Mine.Players.First();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            world.Service.SetShortlistedAsync(TransferWorld.UserId, world.Season.Id, own.Id, true));
    }

    [Fact]
    public void TheListHasACeiling()
    {
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s" };

        for (var i = 0; i < Shortlist.MaximumPlayers; i++)
            Shortlist.Add(season, Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => Shortlist.Add(season, Guid.NewGuid()));
        Assert.Equal(Shortlist.MaximumPlayers, Shortlist.Read(season).Count);
    }

    [Fact]
    public async Task AnotherManagersSeasonIsNotFound()
    {
        using var world = new TransferWorld();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            world.Service.SetShortlistedAsync("someone-else", world.Season.Id, world.TheirPlayer().Id, true));
    }
}
