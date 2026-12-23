using TactIQ.Application.Scheduling;
using TactIQ.Application.Seasons;
using TactIQ.Application.Standings;
using TactIQ.Application.Statistics;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The captain: named by the manager or else the natural leader, and a
/// steadying hand on the pitch at half-time and in defeat.
/// </summary>
public class CaptaincyTests
{
    [Fact]
    public void WithNoneNamedTheArmbandGoesToTheBestPlayerWithAWeightForYears()
    {
        var team = TestTeamFactory.CreateWithBench("T", 70);
        foreach (var p in team.Players) { p.Overall = 70; p.Age = 24; }
        var star = team.Players[3];
        star.Overall = 80;
        var veteran = team.Players[4];
        veteran.Overall = 76;
        veteran.Age = 34; // 76 + 5 = 81

        Assert.Equal(veteran, Captaincy.Of(team.Players, null));

        veteran.Age = 30; // 76 + 3 = 79
        Assert.Equal(star, Captaincy.Of(team.Players, null));
    }

    [Fact]
    public void TheNamedManKeepsItUntilHeLeaves()
    {
        var team = TestTeamFactory.CreateWithBench("T", 70);
        var named = team.Players.Last();

        Assert.Equal(named, Captaincy.Of(team.Players, named.Id));
        Assert.NotEqual(named, Captaincy.Of(team.Players.Where(p => p != named), named.Id));
    }

    [Theory]
    [InlineData(-2, -1)]
    [InlineData(-1, 0)]
    [InlineData(3, 3)]
    public void ACaptainHalvesOnlyTheHarmOfATalk(int percent, int steadied) =>
        Assert.Equal(steadied, Captaincy.Steadied(percent));

    [Fact]
    public void AMisjudgedTalkCostsHalfWithTheCaptainOnThePitchAndInFullWithout()
    {
        var team = TestTeamFactory.CreateWithBench("T", 75);
        var engine = new MatchEngine(new Random(1));

        var led = engine.CreateSide(team, isHome: true, TacticalStyle.Balanced);
        Assert.Equal(-1, HalfTimeTalk.Give(led, TalkTone.Demand, ownGoals: 2, theirGoals: 0));

        team.CaptainId = team.Players.First(p => !p.IsStarter).Id;
        var leaderless = engine.CreateSide(team, isHome: true, TacticalStyle.Balanced);
        Assert.Equal(-2, HalfTimeTalk.Give(leaderless, TalkTone.Demand, ownGoals: 2, theirGoals: 0));
    }

    [Fact]
    public void ADefeatStingsLessForThoseWhoPlayedItBesideTheirCaptain()
    {
        var home = TestTeamFactory.CreateWithBench("H", 78);
        var away = TestTeamFactory.CreateWithBench("A", 78);
        var captain = home.Players.First(p => p.IsStarter && p.Position == Position.MID);
        home.CaptainId = captain.Id;
        var defender = home.Players.First(p => p.IsStarter && p.Position == Position.DEF);

        SquadAftermath.Apply(Between(home, away, 0, 1),
            home.Players.Concat(away.Players).Where(p => p.IsStarter).Select(p => Played(p)).ToList());

        // −3 for the defeat, given 2 back: the captain played.
        Assert.Equal(PlayerSpirit.NeutralMorale - 1, defender.Morale);

        var withoutHim = TestTeamFactory.CreateWithBench("H2", 78);
        withoutHim.CaptainId = withoutHim.Players.First(p => p.IsStarter && p.Position == Position.MID).Id;
        var other = withoutHim.Players.First(p => p.IsStarter && p.Position == Position.DEF);
        SquadAftermath.Apply(Between(withoutHim, away, 0, 1),
            withoutHim.Players.Concat(away.Players)
                .Where(p => p.IsStarter && p.Id != withoutHim.CaptainId).Select(p => Played(p)).ToList());

        Assert.Equal(PlayerSpirit.NeutralMorale - 3, other.Morale);
    }

    [Fact]
    public async Task NamingACaptainPleasesHimAndStingsTheManWhoLosesIt()
    {
        var (db, season, team) = await WorldAsync();
        using var _ = db;
        var service = new SeasonService(
            db, new RoundRobinScheduleGenerator(), new TeamFactory(new Random(1)),
            new MatchEngine(new Random(2)), new StandingsCalculator(), new StatisticsCalculator());
        var old = Captaincy.Of(team.Players, null)!;
        var named = team.Players.First(p => p != old && !p.IsStarter);

        var dto = await service.SetCaptainAsync("u", season.Id, named.Id);

        Assert.Equal(named.Id, dto.CaptainId);
        Assert.Equal(named.Id, team.CaptainId);
        Assert.Equal(PlayerSpirit.NeutralMorale + Captaincy.NamedMorale, named.Morale);
        Assert.Equal(PlayerSpirit.NeutralMorale + Captaincy.StrippedMorale, old.Morale);

        // Naming him again changes nothing.
        await service.SetCaptainAsync("u", season.Id, named.Id);
        Assert.Equal(PlayerSpirit.NeutralMorale + Captaincy.NamedMorale, named.Morale);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SetCaptainAsync("u", season.Id, Guid.NewGuid()));
    }

    private static Match Between(Team home, Team away, int homeGoals, int awayGoals) => new()
    {
        Id = Guid.NewGuid(), HomeTeam = home, AwayTeam = away, HomeTeamId = home.Id, AwayTeamId = away.Id,
        HomeGoals = homeGoals, AwayGoals = awayGoals
    };

    // A neutral showing, so the result and the captain are all that move morale.
    private static PlayerAftermath Played(Player p) =>
        new(p.Id, 80, false, false, 0, Minutes: 90, Rating: PlayerSpirit.NeutralForm);

    private static async Task<(TestDbContext Db, Season Season, Team Team)> WorldAsync()
    {
        var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "u", Name = "s", GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow, Year = 1
        };
        var team = TestTeamFactory.CreateWithBench("Mine", 75);
        team.SeasonId = season.Id;
        season.UserTeamId = team.Id;
        db.Seasons.Add(season);
        db.Teams.Add(team);
        await db.SaveChangesAsync();
        return (db, season, team);
    }
}
