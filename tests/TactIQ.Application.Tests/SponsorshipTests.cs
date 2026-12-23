using TactIQ.Application.Careers;
using TactIQ.Application.Finances;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The shirt sponsor: three deals of about the same worth, a sure sum, a
/// bonus for each league win or a bonus for the finish, chosen in the first
/// weeks and paid into the books under Sponsor.
/// </summary>
public class SponsorshipTests
{
    private const decimal Income = 100_000m;

    [Fact]
    public void EachDealPaysItsShareAtSigning()
    {
        var club = Club("A", Guid.NewGuid());

        Assert.Equal(600_000m, Sponsorship.Worth(club));
        Assert.Equal(600_000m, Sponsorship.SigningFee(club, SponsorDeal.Fixed));
        Assert.Equal(300_000m, Sponsorship.SigningFee(club, SponsorDeal.PerWin));
        Assert.Equal(240_000m, Sponsorship.SigningFee(club, SponsorDeal.Finish));
    }

    [Fact]
    public void AWinIsWorthTheSameShareOfAnyLeagueSeason()
    {
        var club = Club("A", Guid.NewGuid());

        // 600,000 × 1.2 over 38 matches, and over 34.
        Assert.Equal(19_000m, Sponsorship.WinBonus(club, 20));
        Assert.Equal(21_000m, Sponsorship.WinBonus(club, 18));
    }

    [Theory]
    [InlineData(5, 5, 540_000)]   // met: 0.9
    [InlineData(2, 5, 720_000)]   // three places higher: 1.2
    [InlineData(1, 10, 840_000)]  // nine higher, capped at five: 1.4
    [InlineData(7, 5, 180_000)]   // two lower: 0.3
    [InlineData(8, 5, 0)]         // three lower: nothing
    public void TheFinishBonusRewardsBeatingTheExpectedPlace(int finish, int expected, int bonus)
    {
        var club = Club("A", Guid.NewGuid());

        Assert.Equal(bonus, Sponsorship.FinishBonus(club, finish, expected));
    }

    [Fact]
    public async Task AClubThatHasNotChosenBySeasonWeekThreeTakesTheSureSum()
    {
        var (db, season, mine, other, _) = await WorldAsync(week: 2);
        using var _ = db;
        mine.SponsorDeal = SponsorDeal.PerWin;
        await db.SaveChangesAsync();

        await new ClubAccounts(db).PayWeekAsync(season.Id, default);
        Assert.Equal(SponsorDeal.None, other.SponsorDeal);
        Assert.Equal(0m, other.Ledger.Sponsor);

        season.CurrentWeek = 3;
        await db.SaveChangesAsync();
        await new ClubAccounts(db).PayWeekAsync(season.Id, default);

        Assert.Equal(SponsorDeal.Fixed, other.SponsorDeal);
        Assert.Equal(2_400_000m, other.Ledger.Sponsor);
        Assert.Equal(SponsorDeal.PerWin, mine.SponsorDeal);
        Assert.Equal(0m, mine.Ledger.Sponsor);
        Assert.Equal(other.Budget - 1_000_000m, other.Ledger.Balance);
    }

    [Fact]
    public async Task ALeagueWinPaysTheBonusOnceToAClubOnThatDeal()
    {
        var (db, season, mine, other, league) = await WorldAsync(week: 1);
        using var _ = db;
        mine.SponsorDeal = SponsorDeal.PerWin;
        other.SponsorDeal = SponsorDeal.PerWin;
        db.Matches.Add(Match(league, other, mine, homeGoals: 0, awayGoals: 2));
        await db.SaveChangesAsync();

        var accounts = new ClubAccounts(db);
        await accounts.PayWeekAsync(season.Id, default);
        await db.SaveChangesAsync();
        await accounts.TakeGatesAsync(season.Id, default);

        // A worth of 2,400,000 × 1.2 over 38 matches.
        Assert.Equal(76_000m, mine.Ledger.Sponsor);
        Assert.Equal(0m, other.Ledger.Sponsor);
    }

    [Fact]
    public async Task TheFinishBonusComesWithTheLeaguesPrizeMoney()
    {
        var (db, _, mine, other, league) = await WorldAsync(week: 40);
        using var _ = db;
        mine.SponsorDeal = SponsorDeal.Finish;
        mine.ExpectedFinish = 2;
        other.SponsorDeal = SponsorDeal.Fixed;
        db.Matches.Add(Match(league, mine, other, homeGoals: 1, awayGoals: 0));
        league.TeamCount = 2;
        league.CurrentWeek = 3; // past both rounds of a two-club league
        await db.SaveChangesAsync();

        await new SeasonPayout(db, new StandingsCalculator()).PayLeagueAsync(league, default);

        // First when second was expected: 0.9 and a tenth of 2,400,000.
        Assert.Equal(2_400_000m, mine.Ledger.Sponsor);
        Assert.Equal(0m, other.Ledger.Sponsor);
    }

    [Fact]
    public async Task TheManagerSignsOnceAndOnlyWhileTheOffersAreOpen()
    {
        var (db, season, mine, _, _) = await WorldAsync(week: 1);
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());

        var shown = await office.GetAsync("u", season.Id);
        var sponsor = shown.Finances!.Sponsor!;
        Assert.True(sponsor.IsOpen);
        Assert.Equal([SponsorDeal.Fixed, SponsorDeal.PerWin, SponsorDeal.Finish], sponsor.Offers.Select(o => o.Deal));

        var start = mine.Budget;
        var signed = await office.SignSponsorAsync("u", season.Id, SponsorDeal.Finish);

        Assert.Equal(SponsorDeal.Finish, mine.SponsorDeal);
        Assert.Equal(960_000m, mine.Budget - start);
        Assert.False(signed.Finances!.Sponsor!.IsOpen);
        Assert.Equal(960_000m, signed.Finances.Sponsor.EarnedThisSeason);

        var again = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            office.SignSponsorAsync("u", season.Id, SponsorDeal.Fixed));
        Assert.Equal("Bu mövsümün sponsor müqaviləsi artıq imzalanıb.", again.Message);

        mine.SponsorDeal = SponsorDeal.None;
        season.CurrentWeek = Sponsorship.Deadline;
        await db.SaveChangesAsync();
        var late = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            office.SignSponsorAsync("u", season.Id, SponsorDeal.Fixed));
        Assert.Equal("Sponsor təkliflərini yalnız mövsümün ilk 3 həftəsində seçmək olar.", late.Message);
    }

    private static async Task<(TestDbContext Db, Season Season, Team Mine, Team Other, Competition League)> WorldAsync(int week)
    {
        var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "u", Name = "s", GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow, CurrentWeek = week, Year = 1
        };
        var mine = Club("Mine", season.Id);
        var other = Club("Other", season.Id);
        mine.WeeklyIncome = other.WeeklyIncome = 400_000m;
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

    private static Match Match(Competition league, Team home, Team away, int homeGoals, int awayGoals) => new()
    {
        Id = Guid.NewGuid(), CompetitionId = league.Id, HomeTeamId = home.Id, AwayTeamId = away.Id,
        WeekNumber = 1, Day = 6, IsPlayed = true, HomeGoals = homeGoals, AwayGoals = awayGoals
    };
}
