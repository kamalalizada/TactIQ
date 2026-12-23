using TactIQ.Application.Careers;
using TactIQ.Application.Standings;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

/// <summary>
/// A manager's name rises with good years and falls with dismissals, and
/// only clubs within its reach offer him a job.
/// </summary>
public class JobMarketTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid(), E = Guid.NewGuid();

    private static readonly (Guid, double)[] Market = [(A, 84), (B, 80), (C, 76.5), (D, 74), (E, 66)];

    [Fact]
    public void ClubsWithinReachCallTheClosestToHisStandingFirst()
    {
        // Reach is one point: 80 is in for a 79, 84 is not.
        Assert.Equal([B, C, D], JobMarket.Offers(79, Market, []));
        Assert.Equal([C, D, E], JobMarket.Offers(79, Market, [B]));
    }

    [Fact]
    public void AfterAGoodYearOnlyStrongerClubsCall()
    {
        Assert.Equal([B, C], JobMarket.Offers(79, Market, [D], above: 74));
        // Nobody stronger in reach: nobody calls.
        Assert.Empty(JobMarket.Offers(70, Market, [D], above: 74));
    }

    [Fact]
    public void ADismissedManagerWithNothingInReachStillHearsFromTheNearest()
    {
        Assert.Equal([E, D, C], JobMarket.Offers(55, Market, []));
    }

    [Fact]
    public void AYearMovesHisNameByTheGoalAndTheTrophies()
    {
        Assert.Equal(72, JobMarket.AfterSeason(70, goalMet: true, []));
        Assert.Equal(68, JobMarket.AfterSeason(70, goalMet: false, []));
        Assert.Equal(75, JobMarket.AfterSeason(70, goalMet: true, [CompetitionKind.League, CompetitionKind.DomesticCup]));
        Assert.Equal(JobMarket.Highest, JobMarket.AfterSeason(94, goalMet: true, [CompetitionKind.League]));
        Assert.Equal(JobMarket.Lowest, JobMarket.Initial(41.2));
        Assert.Equal(77, JobMarket.Initial(76.5));
    }

    [Fact]
    public async Task AManagerWhoMetHisGoalIsOfferedStrongerClubsAndMayTakeOneBeforeKickOff()
    {
        using var world = new CareerWorld();

        world.Season.UserTeamId = world.Clubs[2].Id;
        world.Season.BoardGoal = BoardGoal.TopHalf;
        world.Season.BoardTargetRank = 4;
        world.Season.BoardConfidence = 60;
        world.Season.ManagerReputation = 85;
        await world.Db.SaveChangesAsync();

        var summary = await world.Rollover.AdvanceAsync(world.Season, new Random(6), default);

        Assert.True(summary.Board!.Met);
        Assert.Equal(87, world.Season.ManagerReputation);
        Assert.Equal(
            new[] { world.Clubs[0].Id, world.Clubs[1].Id }.Order(),
            world.Season.JobOffers.Order());

        var service = new Seasons.SeasonService(
            world.Db, new Scheduling.RoundRobinScheduleGenerator(), new Seeding.TeamFactory(new Random(1)),
            new Simulation.MatchEngine(new Random(2)), new StandingsCalculator(), new Statistics.StatisticsCalculator());

        // The new year is not a free choice: a club that has not called is refused.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SetUserTeamAsync(CareerWorld.UserId, world.Season.Id, world.Clubs[3].Id));

        await service.SetUserTeamAsync(CareerWorld.UserId, world.Season.Id, world.Clubs[1].Id);
        Assert.Equal(world.Clubs[1].Id, world.Season.UserTeamId);
        Assert.Empty(world.Season.JobOffers);

        var career = await world.Service.GetAsync(CareerWorld.UserId, world.Season.Id);
        Assert.Equal(87, career.Reputation);
    }

    [Fact]
    public async Task AManagerDismissedDuringTheYearWhoTookNoJobIsOfferedOneAtTheSummer()
    {
        using var world = new CareerWorld();

        // Dismissed in the spring by club 2, he let the offers lapse.
        world.Season.UserTeamId = null;
        world.Season.SackedBy = world.Clubs[2].Name;
        world.Season.ManagerReputation = 72;
        world.Season.JobOffers = [];
        await world.Db.SaveChangesAsync();

        await world.Rollover.AdvanceAsync(world.Season, new Random(6), default);

        Assert.NotEmpty(world.Season.JobOffers);
        Assert.DoesNotContain(world.Clubs[2].Id, world.Season.JobOffers);

        var service = new Seasons.SeasonService(
            world.Db, new Scheduling.RoundRobinScheduleGenerator(), new Seeding.TeamFactory(new Random(1)),
            new Simulation.MatchEngine(new Random(2)), new StandingsCalculator(), new Statistics.StatisticsCalculator());

        var offer = world.Season.JobOffers[0];
        await service.SetUserTeamAsync(CareerWorld.UserId, world.Season.Id, offer);
        Assert.Equal(offer, world.Season.UserTeamId);
    }
}
