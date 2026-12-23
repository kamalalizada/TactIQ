using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>A player away on loan is not the manager's to sell.</summary>
public class LoanSaleTests
{
    private static TransferOffer Bid(TransferWorld world, Player player) => new()
    {
        Id = Guid.NewGuid(),
        SeasonId = world.Season.Id,
        PlayerId = player.Id,
        FromTeamId = world.Mine.Id,
        ToTeamId = world.Theirs.Id,
        Amount = 15_000_000m,
        Status = OfferStatus.Pending,
        WeekMade = 0,
        CreatedAt = DateTime.UtcNow
    };

    [Fact]
    public async Task ABidForAPlayerSinceSentOnLoanCannotBeAccepted()
    {
        using var world = new TransferWorld();
        var player = world.Mine.Players.Last(p => p.Position == Position.FWD);
        var offer = Bid(world, player);
        world.Db.TransferOffers.Add(offer);

        // Sent away after the bid came in.
        Loans.Lend(player, world.Mine, world.Theirs);
        await world.Db.SaveChangesAsync();
        var budget = world.Mine.Budget;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            world.Service.RespondToOfferAsync(TransferWorld.UserId, world.Season.Id, offer.Id, accept: true));

        Assert.Equal(budget, world.Mine.Budget);
        Assert.Equal(world.Mine.Id, player.LoanedFromTeamId);
    }

    [Fact]
    public async Task ABorrowedPlayerCannotBeSold()
    {
        using var world = new TransferWorld();
        var borrowed = world.Theirs.Players.Last(p => p.Position == Position.MID);
        Loans.Lend(borrowed, world.Theirs, world.Mine);
        var offer = Bid(world, borrowed);
        world.Db.TransferOffers.Add(offer);
        await world.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            world.Service.RespondToOfferAsync(TransferWorld.UserId, world.Season.Id, offer.Id, accept: true));

        Assert.Equal(world.Mine.Id, borrowed.TeamId);
    }
}
