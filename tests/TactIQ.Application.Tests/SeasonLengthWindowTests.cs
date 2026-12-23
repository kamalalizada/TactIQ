using TactIQ.Application.Europe;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The manager's window and the computer clubs' market count the season alike,
/// play-off weeks included, so the winter window opens for both in one week.
/// </summary>
public class SeasonLengthWindowTests
{
    [Fact]
    public async Task WithASecondDivisionTheManagersWinterWindowOpensWithTheComputers()
    {
        using var world = new TransferWorld(week: 0);
        world.Db.Competitions.Add(new Competition
        {
            Id = Guid.NewGuid(), SeasonId = world.Season.Id, Name = "Liqa 2", Country = "England",
            Kind = CompetitionKind.League, TeamCount = 24, Division = 2, CurrentWeek = 1,
        });
        await world.Db.SaveChangesAsync();

        var length = await SeasonCalendar.LengthAsync(world.Db, world.Season.Id, default);
        Assert.Equal(48, length);
        var opens = TransferWindowRules.WinterOpensAt(length);

        world.Season.CurrentWeek = opens - 1;
        await world.Db.SaveChangesAsync();
        var before = await world.Service.GetWindowAsync(TransferWorld.UserId, world.Season.Id);
        Assert.False(before.IsOpen);

        world.Season.CurrentWeek = opens;
        await world.Db.SaveChangesAsync();
        var at = await world.Service.GetWindowAsync(TransferWorld.UserId, world.Season.Id);
        Assert.True(at.IsOpen);
        Assert.Equal(TransferWindow.Winter, at.Window);
    }
}
