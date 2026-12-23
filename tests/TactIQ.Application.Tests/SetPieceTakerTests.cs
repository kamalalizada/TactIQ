using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Seasons;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Statistics;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

/// <summary>
/// The manager can name who takes corners, free kicks and penalties. A named
/// man takes them while he is on the pitch; otherwise the best man for the job
/// does, as before.
/// </summary>
public class SetPieceTakerTests
{
    private const string UserId = "manager-1";

    private static MatchSide Side(Team team) =>
        new MatchEngine(new Random(1)).CreateSide(team, true, TacticalStyle.Balanced);

    [Fact]
    public void ANamedTakerOnThePitchTakesThemAheadOfTheBestMan()
    {
        var team = TestTeamFactory.CreateWithBench("Own", 75);
        var best = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.CM);
        best.Shooting = 95;
        best.Passing = 97;
        var named = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.CB);
        team.CornerTakerId = named.Id;
        team.FreeKickTakerId = named.Id;
        team.PenaltyTakerId = named.Id;

        var side = Side(team);

        Assert.Equal(named.Id, AttackResolver.CornerTaker(side)!.Id);
        Assert.Equal(named.Id, AttackResolver.FreeKickTaker(side)!.Id);
        Assert.Equal(named.Id, AttackResolver.PenaltyTaker(side)!.Id);
    }

    [Fact]
    public void ANamedTakerOnTheBenchOrInGoalLeavesItToTheBestMan()
    {
        var team = TestTeamFactory.CreateWithBench("Own", 75);
        var best = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.CM);
        best.Shooting = 95;
        var benched = team.Players.First(p => !p.IsStarter && p.Position != Position.GK);
        var keeper = team.Players.First(p => p.IsStarter && p.Position == Position.GK);
        team.PenaltyTakerId = benched.Id;
        team.FreeKickTakerId = keeper.Id;

        var side = Side(team);

        Assert.Equal(best.Id, AttackResolver.PenaltyTaker(side)!.Id);
        Assert.NotEqual(keeper.Id, AttackResolver.FreeKickTaker(side)!.Id);
    }

    [Fact]
    public async Task TheManagerNamesTakersFromHisOwnOutfieldPlayers()
    {
        var db = TestDbContext.Create();
        var service = new SeasonService(
            db, new RoundRobinScheduleGenerator(), new TeamFactory(new Random(5)),
            new MatchEngine(new Random(6)), new StandingsCalculator(), new StatisticsCalculator());
        var summary = await service.CreateAsync(UserId, new CreateSeasonRequest("Takers", GameMode.GodMode, null));

        var season = db.Seasons.Single(s => s.Id == summary.Id);
        var club = await db.Teams.Include(t => t.Players).FirstAsync(t => t.SeasonId == season.Id);
        season.UserTeamId = club.Id;
        await db.SaveChangesAsync();

        var outfield = club.Players.First(p => p.Position != Position.GK);
        var keeper = club.Players.First(p => p.Position == Position.GK);
        var stranger = await db.Players.FirstAsync(p => p.TeamId != club.Id);

        var dto = await service.SetSetPieceTakersAsync(
            UserId, season.Id, new SetPieceTakersRequest(outfield.Id, null, outfield.Id));
        Assert.Equal(outfield.Id, dto.CornerTakerId);
        Assert.Null(dto.FreeKickTakerId);
        Assert.Equal(outfield.Id, dto.PenaltyTakerId);

        var notOurs = await Assert.ThrowsAsync<ArgumentException>(() => service.SetSetPieceTakersAsync(
            UserId, season.Id, new SetPieceTakersRequest(stranger.Id, null, null)));
        Assert.Contains("klubunuzda deyil", notOurs.Message);

        var inGoal = await Assert.ThrowsAsync<ArgumentException>(() => service.SetSetPieceTakersAsync(
            UserId, season.Id, new SetPieceTakersRequest(null, null, keeper.Id)));
        Assert.Contains("Qapıçı", inGoal.Message);

        // A refused choice changes nothing; clearing them all hands back to the engine.
        db.ChangeTracker.Clear();
        Assert.Equal(outfield.Id, (await db.Teams.SingleAsync(t => t.Id == club.Id)).PenaltyTakerId);
        var cleared = await service.SetSetPieceTakersAsync(
            UserId, season.Id, new SetPieceTakersRequest(null, null, null));
        Assert.Null(cleared.CornerTakerId);
        Assert.Null(cleared.PenaltyTakerId);
    }
}
