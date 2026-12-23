using TactIQ.Application.Careers;
using TactIQ.Application.Finances;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The season's books: every euro that moves the budget is written under the
/// heading it moved by, so the books add up to what the budget did.
/// </summary>
public class ClubLedgerTests
{
    private const decimal Income = 400_000m;

    [Fact]
    public async Task AWeekOfIncomeWagesAndGateIsWrittenAndAddsUpToTheBudget()
    {
        var (db, season, mine, other, league) = await WorldAsync();
        using var _ = db;
        db.Matches.Add(Match(league, mine, other));
        await db.SaveChangesAsync();
        var start = mine.Budget;

        await new ClubAccounts(db).PayWeekAsync(season.Id, default);
        await db.SaveChangesAsync();

        Assert.Equal(Gate.Weekly(Income), mine.Ledger.Income);
        Assert.Equal(mine.Players.Sum(p => p.Wage), mine.Ledger.Wages);
        Assert.True(mine.Ledger.Gate > 0);
        Assert.Equal(0m, other.Ledger.Gate);
        Assert.Equal(mine.Budget - start, mine.Ledger.Balance);
        Assert.Equal(other.Budget - start, other.Ledger.Balance);
    }

    [Fact]
    public async Task BetterStaffAreAWeeklyCostInTheBooks()
    {
        var (db, season, mine, other, _) = await WorldAsync();
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());

        var shown = await office.SetStaffAsync("u", season.Id, StaffRole.Fitness, 3);
        await office.SetStaffAsync("u", season.Id, StaffRole.Medical, 2);
        var start = mine.Budget;

        await new ClubAccounts(db).PayWeekAsync(season.Id, default);
        await db.SaveChangesAsync();

        // 4% and 1.5% of the weekly income.
        Assert.Equal(16_000m + 6_000m, mine.Ledger.Staff);
        Assert.Equal(0m, other.Ledger.Staff);
        Assert.Equal(mine.Budget - start, mine.Ledger.Balance);

        var fitness = shown.Finances!.Staff!.Single(s => s.Role == StaffRole.Fitness);
        Assert.Equal(3, fitness.Level);
        Assert.Equal([0m, 6_000m, 16_000m], fitness.Levels.Select(l => l.WeeklyCost));
        Assert.Equal("Fitnes məşqçisi", fitness.Title);
    }

    [Fact]
    public async Task ADearerHireNeedsMoneyButLettingStaffGoDoesNot()
    {
        var (db, season, mine, _, _) = await WorldAsync();
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());
        mine.YouthStaff = 3;
        mine.Budget = -1m;
        await db.SaveChangesAsync();

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            office.SetStaffAsync("u", season.Id, StaffRole.Medical, 2));
        Assert.Equal("Büdcə mənfi olanda daha bahalı heyət tutmaq olmaz.", refused.Message);

        await office.SetStaffAsync("u", season.Id, StaffRole.Youth, 1);
        Assert.Equal(1, mine.YouthStaff);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            office.SetStaffAsync("u", season.Id, StaffRole.Youth, 4));
    }

    [Fact]
    public async Task ABetterYouthCoachPaysForTheWeeksOfTheYearAlreadyGone()
    {
        var (db, season, mine, _, _) = await WorldAsync();
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());
        mine.YouthStaff = 1;
        mine.Budget = 100_000_000m;
        season.CurrentWeek = 20;
        await db.SaveChangesAsync();

        var expected = (ClubStaff.WeeklyCost(mine, 3) - ClubStaff.WeeklyCost(mine, 1)) * 20;
        Assert.True(expected > 0);
        var shown = (await office.GetAsync("u", season.Id)).Finances!.Staff!
            .First(s => s.Role == StaffRole.Youth).Levels.First(l => l.Level == 3).UpFront;
        Assert.Equal(expected, shown);

        await office.SetStaffAsync("u", season.Id, StaffRole.Youth, 3);

        Assert.Equal(100_000_000m - expected, mine.Budget);
        Assert.Equal(expected, mine.Ledger.Staff);

        // A fitness coach works week by week and owes nothing for the past.
        var before = mine.Budget;
        await office.SetStaffAsync("u", season.Id, StaffRole.Fitness, 3);
        Assert.Equal(before, mine.Budget);
    }

    [Fact]
    public async Task AStandAndTheBoardsMoneyAreWrittenAndShownInTheOffice()
    {
        var (db, season, mine, _, _) = await WorldAsync();
        using var _ = db;
        mine.Budget = 100_000_000m;
        season.BoardConfidence = 90;
        await db.SaveChangesAsync();
        var office = new ClubOfficeService(db, new StandingsCalculator());

        var cost = (await office.GetAsync("u", season.Id)).Finances!.Stadium!.NextCost!.Value;
        await office.BuildStandAsync("u", season.Id);
        var answer = await office.AskForBudgetAsync("u", season.Id);
        var books = (await office.GetAsync("u", season.Id)).Finances!;

        Assert.True(answer.Granted);
        Assert.Equal(cost, books.ThisSeason!.Building);
        Assert.Equal(answer.Amount, books.ThisSeason.BoardGrants);
        Assert.Equal(answer.Amount - cost, books.ThisSeason.Balance);
        Assert.Null(books.LastSeason);
    }

    [Fact]
    public void ClosingTheBooksCarriesEveryHeading()
    {
        // Every heading, the ones added later included: a heading the close
        // forgets vanishes from last season's books without a word.
        var club = new Team { Name = "Club" };
        var headings = typeof(ClubLedger).GetProperties().Where(p => p.CanWrite && p.PropertyType == typeof(decimal)).ToList();
        for (var i = 0; i < headings.Count; i++)
            headings[i].SetValue(club.Ledger, (decimal)(i + 1));

        ClubBooks.Close(club);

        Assert.All(headings, h => Assert.Equal((decimal)(headings.IndexOf(h) + 1), (decimal)h.GetValue(club.LastLedger)!));
    }

    [Fact]
    public void ClosingTheBooksMakesThisSeasonLastSeasonsAndStartsANewOne()
    {
        var club = new Team { Name = "Club" };
        club.Ledger.Income = 10m;
        club.Ledger.Gate = 4m;
        club.Ledger.Sales = 30m;
        club.Ledger.Wages = 12m;
        club.Ledger.Purchases = 20m;

        ClubBooks.Close(club);

        Assert.Equal(44m, club.LastLedger.TotalIn);
        Assert.Equal(32m, club.LastLedger.TotalOut);
        Assert.Equal(12m, club.LastLedger.Balance);
        Assert.Equal(0m, club.Ledger.TotalIn);
        Assert.Equal(0m, club.Ledger.TotalOut);

        // A second close, a year on, replaces last season's books.
        club.Ledger.Prizes = 5m;
        ClubBooks.Close(club);
        Assert.Equal(5m, club.LastLedger.Balance);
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
            p.Wage = 5_000m;
        return club;
    }

    private static Match Match(Competition league, Team home, Team away) => new()
    {
        Id = Guid.NewGuid(), CompetitionId = league.Id, HomeTeamId = home.Id, AwayTeamId = away.Id,
        WeekNumber = 1, Day = 6, IsPlayed = true, HomeGoals = 0, AwayGoals = 0
    };
}
