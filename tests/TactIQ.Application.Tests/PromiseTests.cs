using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.News;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The manager tells an unhappy player he will play: heart now, more if he
/// does, and a grudge for the season if he is fit and left out.
/// </summary>
public class PromiseTests
{
    private static Player Unhappy(int morale = 40) => new()
    {
        Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Name = "Sulking", Position = Position.MID,
        Overall = 80, Age = 26, Morale = morale
    };

    [Fact]
    public void APromiseLiftsHimAtOnce()
    {
        var player = Unhappy();

        Assert.Null(Promises.WhyNot(player));
        Promises.Make(player);

        Assert.True(player.PlayingTimePromised);
        Assert.Equal(40 + Promises.Lift, player.Morale);
        Assert.Equal("Sulking artıq söz alıb: növbəti matçda oynamalıdır.", Promises.WhyNot(player));
    }

    [Fact]
    public void AContentInjuredOrDisbelievingPlayerIsNotPromisedAnything()
    {
        Assert.Equal("Sulking razıdır, sözə ehtiyacı yoxdur.",
            Promises.WhyNot(Unhappy(morale: PlayerSpirit.NeutralMorale)));

        var hurt = Unhappy();
        hurt.MatchesInjured = 2;
        Assert.Equal("Sulking növbəti matçda oynaya bilməz.", Promises.WhyNot(hurt));

        var burnt = Unhappy();
        burnt.PromiseBrokenWeek = 7;
        Assert.Equal("Sulking bu mövsüm sözünüzə artıq inanmır.", Promises.WhyNot(burnt));
    }

    [Fact]
    public void KeptBrokenOrPutOff()
    {
        var kept = Unhappy();
        kept.PlayingTimePromised = true;
        Assert.Equal(Promises.Kept, Promises.Settle(kept, played: true, week: 5));
        Assert.False(kept.PlayingTimePromised);
        Assert.Equal(0, kept.PromiseBrokenWeek);

        var broken = Unhappy();
        broken.PlayingTimePromised = true;
        Assert.Equal(Promises.Broken, Promises.Settle(broken, played: false, week: 5));
        Assert.False(broken.PlayingTimePromised);
        Assert.Equal(5, broken.PromiseBrokenWeek);

        var hurt = Unhappy();
        hurt.PlayingTimePromised = true;
        hurt.MatchesSuspended = 1;
        Assert.Equal(0, Promises.Settle(hurt, played: false, week: 5));
        Assert.True(hurt.PlayingTimePromised);

        Assert.Equal(0, Promises.Settle(Unhappy(), played: false, week: 5));
    }

    [Fact]
    public void AMatchSettlesThePromisesOfBothKinds()
    {
        var home = TestTeamFactory.CreateWithBench("Home", 75);
        var away = TestTeamFactory.CreateWithBench("Away", 75);
        var starter = home.Players.First(p => p.IsStarter && p.Position == Position.MID);
        var benched = home.Players.First(p => !p.IsStarter && p.Position == Position.MID);
        foreach (var p in new[] { starter, benched })
        {
            p.Morale = 40;
            p.PlayingTimePromised = true;
        }

        var match = new Match
        {
            Id = Guid.NewGuid(), HomeTeam = home, AwayTeam = away, HomeTeamId = home.Id, AwayTeamId = away.Id,
            WeekNumber = 9, HomeGoals = 0, AwayGoals = 0, IsPlayed = true
        };
        var played = home.Players.Concat(away.Players)
            .Where(p => p.IsStarter)
            .Select(p => new PlayerAftermath(p.Id, 80, false, false, 0, 90, PlayerSpirit.NeutralForm))
            .ToList();

        SquadAftermath.Apply(match, played);

        // A draw and an ordinary game: what moved him was the promise.
        Assert.Equal(40 + Promises.Kept, starter.Morale);
        Assert.False(starter.PlayingTimePromised);
        Assert.True(benched.Morale < 40 + Promises.Broken + 1);
        Assert.Equal(9, benched.PromiseBrokenWeek);
    }

    [Fact]
    public void ANewSeasonWipesTheSlate()
    {
        var player = Unhappy();
        player.PlayingTimePromised = true;
        player.PromiseBrokenWeek = 12;

        Promises.NewSeason(player);

        Assert.False(player.PlayingTimePromised);
        Assert.Equal(0, player.PromiseBrokenWeek);
    }

    [Fact]
    public async Task TheManagerMakesAPromiseFromTheOfficeAndTheFeedReportsABrokenOne()
    {
        using var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "u", Name = "s", GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow, CurrentWeek = 4, Year = 1
        };
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        club.SeasonId = season.Id;
        club.Country = "England";
        season.UserTeamId = club.Id;
        var player = club.Players.First(p => !p.IsStarter);
        player.Morale = 30;
        var content = club.Players.First(p => p.IsStarter);
        db.Seasons.Add(season);
        db.Teams.Add(club);
        await db.SaveChangesAsync();
        var office = new ClubOfficeService(db, new StandingsCalculator());

        var dto = await office.PromiseAsync("u", season.Id, player.Id);

        Assert.True(dto.PlayingTimePromised);
        Assert.Equal(30 + Promises.Lift, dto.Morale);
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => office.PromiseAsync("u", season.Id, content.Id));
        Assert.EndsWith("razıdır, sözə ehtiyacı yoxdur.", refused.Message);

        // The week's match came and went without him.
        player.PlayingTimePromised = false;
        player.PromiseBrokenWeek = 4;
        player.Morale = 26;
        await db.SaveChangesAsync();
        await new Newsroom(db, new StandingsCalculator()).WriteWeekAsync(season, 38, Newsroom.Take(season));

        var item = Assert.Single(await db.NewsItems.Where(n => n.Kind == NewsKind.Promise).ToListAsync());
        Assert.Equal($"{player.Name} sözünüzü tutmadığınız üçün narazıdır", item.Headline);
        Assert.Contains("Əhvalı 26-ə düşdü", item.Body);
    }
}
