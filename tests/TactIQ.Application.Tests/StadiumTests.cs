using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Finances;
using TactIQ.Application.News;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// A new stand: money from the budget now, a bigger gate once it opens.
/// </summary>
public class StadiumTests
{
    private const decimal Income = 400_000m;

    [Fact]
    public void TheFirstStandPaysForItselfInFiveSeasonsAndEachNextCostsMore()
    {
        var gain = Stadium.SeasonGain(Income, 38);
        Assert.Equal(Stadium.StandSize * Gate.Share * Income * 38, gain);

        var first = Stadium.Cost(Income, 38, stands: 0);
        var second = Stadium.Cost(Income, 38, stands: 1);
        var third = Stadium.Cost(Income, 38, stands: 2);

        Assert.InRange(first, gain * Stadium.PaybackSeasons - 50_000m, gain * Stadium.PaybackSeasons + 50_000m);
        Assert.True(first < second && second < third);
        Assert.Equal(1.1m, Stadium.Capacity(1));
        Assert.Equal(1.3m, Stadium.Capacity(Stadium.MaxStands));
    }

    [Fact]
    public void AStandCannotBeStartedWhileOneIsBuiltOrTheGroundIsFullOrTheMoneyIsShort()
    {
        Assert.Equal("Tribuna hələ tikilir: 5 həftə qalıb.", Stadium.WhyNot(0, 5, 100m, 10m));
        Assert.Equal("Stadion artıq ən böyük ölçüdədir.", Stadium.WhyNot(Stadium.MaxStands, 0, 100m, 10m));
        Assert.Equal("Büdcə tribunanın qiymətinə çatmır.", Stadium.WhyNot(0, 0, 9m, 10m));
        Assert.Null(Stadium.WhyNot(0, 0, 10m, 10m));
    }

    [Fact]
    public async Task AStandOpensAfterItsWeeksAndTheNextGateIsBigger()
    {
        var (db, season, mine, other, league) = await WorldAsync();
        using var _ = db;
        mine.StandWeeksLeft = 1;
        var plain = Match(league, other, mine);
        db.Matches.Add(plain);
        await db.SaveChangesAsync();

        var accounts = new ClubAccounts(db);
        await accounts.PayWeekAsync(season.Id, default);
        await accounts.BuildWeekAsync(season.Id, default);
        await db.SaveChangesAsync();

        Assert.Equal(1, mine.Stands);
        Assert.Equal(0, mine.StandWeeksLeft);

        // Two clubs alike in everything but the stand, each at home once to
        // the other on the same footing.
        var bigger = Match(league, mine, other);
        db.Matches.Add(bigger);
        await db.SaveChangesAsync();
        await accounts.TakeGatesAsync(season.Id, default);

        Assert.InRange(bigger.GateReceipts!.Value / plain.GateReceipts!.Value, 1.09m, 1.11m);

        // Nothing is building any more, so another week changes nothing.
        await accounts.BuildWeekAsync(season.Id, default);
        Assert.Equal(1, mine.Stands);
    }

    [Fact]
    public async Task TheManagerPaysForAStandAndCannotStartASecondUntilItOpens()
    {
        var (db, season, mine, _, _) = await WorldAsync();
        using var __ = db;
        mine.Budget = 100_000_000m;
        await db.SaveChangesAsync();
        var office = new ClubOfficeService(db, new StandingsCalculator());

        var before = (await office.GetAsync("u", season.Id)).Finances!.Stadium!;
        Assert.Null(before.Blocked);
        Assert.Equal(0, before.Stands);

        var after = await office.BuildStandAsync("u", season.Id);

        Assert.Equal(100_000_000m - before.NextCost!.Value, after.Finances!.Budget);
        Assert.Equal(Stadium.WorksWeeks, after.Finances.Stadium!.WeeksLeft);
        Assert.Equal($"Tribuna hələ tikilir: {Stadium.WorksWeeks} həftə qalıb.", after.Finances.Stadium.Blocked);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => office.BuildStandAsync("u", season.Id));
        Assert.StartsWith("Tribuna hələ tikilir", refused.Message);
    }

    [Fact]
    public async Task AClubThatCannotAffordItIsTurnedAway()
    {
        var (db, season, mine, _, _) = await WorldAsync();
        using var __ = db;
        mine.Budget = 1_000m;
        await db.SaveChangesAsync();
        var office = new ClubOfficeService(db, new StandingsCalculator());

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => office.BuildStandAsync("u", season.Id));

        Assert.Equal("Büdcə tribunanın qiymətinə çatmır.", refused.Message);
        Assert.Equal(1_000m, mine.Budget);
        Assert.Equal(0, mine.StandWeeksLeft);
    }

    [Fact]
    public async Task TheFeedSaysWhenTheStandOpens()
    {
        var (db, season, mine, _, _) = await WorldAsync();
        using var _ = db;
        mine.StandWeeksLeft = 1;
        await db.SaveChangesAsync();

        var before = Newsroom.Take(season, null, await Newsroom.StandWeeksLeftAsync(db, mine.Id, default));
        await new ClubAccounts(db).BuildWeekAsync(season.Id, default);
        await db.SaveChangesAsync();
        await new Newsroom(db, new StandingsCalculator()).WriteWeekAsync(season, 38, before);

        var item = Assert.Single(await db.NewsItems.Where(n => n.Kind == NewsKind.Stadium).ToListAsync());
        Assert.Equal("Mine: yeni tribuna açıldı", item.Headline);
        Assert.StartsWith("Stadion indi başlanğıcdakından 10% böyükdür", item.Body);
    }

    [Fact]
    public void AComputerClubBuildsWhenItFinishedHighAndHasMoneyToSpare()
    {
        var club = Club("Rich", Guid.NewGuid());
        var cost = Stadium.Cost(Income, 38, 0);
        club.Budget = Stadium.AiSpareMoney * cost;

        Assert.True(Stadium.AiBuilds(club, finish: 6, tableSize: 20, seasonWeeks: 38));
        Assert.False(Stadium.AiBuilds(club, finish: 7, tableSize: 20, seasonWeeks: 38));

        club.Budget -= 1m;
        Assert.False(Stadium.AiBuilds(club, finish: 1, tableSize: 20, seasonWeeks: 38));

        club.Budget = 10 * cost;
        Stadium.Start(club, 38);
        Assert.Equal(9 * cost, club.Budget);
        Assert.Equal(Stadium.WorksWeeks, club.StandWeeksLeft);
        Assert.False(Stadium.AiBuilds(club, finish: 1, tableSize: 20, seasonWeeks: 38));

        club.StandWeeksLeft = 0;
        club.Stands = Stadium.MaxStands;
        Assert.False(Stadium.AiBuilds(club, finish: 1, tableSize: 20, seasonWeeks: 38));
    }

    private static async Task<(TestDbContext Db, Season Season, Team Mine, Team Other, Competition League)> WorldAsync()
    {
        var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "u", Name = "s", GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow, CurrentWeek = 3, Year = 1
        };
        var mine = Club("Mine", season.Id);
        var other = Club("Other", season.Id);
        season.UserTeamId = mine.Id;
        var league = new Competition
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, Name = "Liqa", Kind = CompetitionKind.League,
            Country = "England", Division = 1, TeamCount = 20
        };
        league.Entries.AddRange(new[] { mine, other }.Select(t =>
            new CompetitionEntry { Id = Guid.NewGuid(), CompetitionId = league.Id, TeamId = t.Id }));

        db.Seasons.Add(season);
        db.Teams.AddRange(mine, other);
        db.Competitions.Add(league);
        await db.SaveChangesAsync();
        return (db, season, mine, other, league);
    }

    private static Team Club(string name, Guid seasonId)
    {
        var club = TestTeamFactory.CreateWithBench(name, 75);
        club.SeasonId = seasonId;
        club.Country = "England";
        club.Division = 1;
        club.Budget = 1_000_000m;
        club.WeeklyIncome = Income;
        foreach (var p in club.Players)
            p.Wage = 0m;
        return club;
    }

    /// <summary>A played draw, so both sides come out of it on the same league footing.</summary>
    private static Match Match(Competition league, Team home, Team away) => new()
    {
        Id = Guid.NewGuid(), CompetitionId = league.Id, HomeTeamId = home.Id, AwayTeamId = away.Id,
        WeekNumber = 1, Day = 6, IsPlayed = true, HomeGoals = 0, AwayGoals = 0
    };
}
