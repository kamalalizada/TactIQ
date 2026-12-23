using TactIQ.Application.Careers;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The manager asks the board for transfer money: once a half-season, granted
/// on trust and a club out of debt, and never free.
/// </summary>
public class BoardBudgetTests
{
    private const decimal Income = 1_000_000m;

    [Fact]
    public void ATrustingBoardIsGenerousAndAWaryOneModest()
    {
        var generous = BoardBudget.Decide(BoardBudget.GenerousFrom, 5_000_000m, Income);
        var modest = BoardBudget.Decide(BoardBudget.MinConfidence, 5_000_000m, Income);

        Assert.True(generous.Granted);
        Assert.Equal(Income * BoardBudget.GenerousWeeks, generous.Amount);
        Assert.Equal(-BoardBudget.GrantedCost, generous.ConfidenceChange);
        Assert.True(modest.Granted);
        Assert.Equal(Income * BoardBudget.ModestWeeks, modest.Amount);
    }

    [Fact]
    public void ABoardThatDoesNotTrustHimSaysNoAndThinksLessOfHim()
    {
        var answer = BoardBudget.Decide(BoardBudget.MinConfidence - 1, 5_000_000m, Income);

        Assert.False(answer.Granted);
        Assert.Equal(0m, answer.Amount);
        Assert.Equal(-BoardBudget.RefusedCost, answer.ConfidenceChange);
    }

    [Fact]
    public void AClubInDebtGetsNothingWhateverTheBoardThinks()
    {
        var answer = BoardBudget.Decide(95, -1m, Income);

        Assert.False(answer.Granted);
        Assert.Equal(0, answer.ConfidenceChange);
        Assert.StartsWith("Klubun büdcəsi mənfidədir", answer.Message);
    }

    [Fact]
    public void EachHalfOfTheSeasonAllowsOneRequest()
    {
        var winter = TransferWindowRules.WinterOpensAt(38);

        Assert.Equal(BoardBudget.HalfOf(2, 0, 38), BoardBudget.HalfOf(2, winter - 1, 38));
        Assert.NotEqual(BoardBudget.HalfOf(2, winter - 1, 38), BoardBudget.HalfOf(2, winter, 38));
        Assert.NotEqual(BoardBudget.HalfOf(2, winter, 38), BoardBudget.HalfOf(3, 0, 38));
    }

    [Fact]
    public async Task TheMoneyComesInOnceAndASecondRequestWaitsForTheNextHalf()
    {
        var (db, season, club) = await OfficeAsync(confidence: 85, budget: 2_000_000m);
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());

        Assert.Null((await office.GetAsync("u", season.Id)).Board.BudgetAskBlocked);

        var answer = await office.AskForBudgetAsync("u", season.Id);

        Assert.True(answer.Granted);
        Assert.Equal(2_000_000m + Income * BoardBudget.GenerousWeeks, club.Budget);
        Assert.Equal(85 - BoardBudget.GrantedCost, season.BoardConfidence);
        Assert.Equal("Mövsümün bu yarısında artıq büdcə istəmisiniz.", answer.Office.Board.BudgetAskBlocked);

        var again = await Assert.ThrowsAsync<InvalidOperationException>(() => office.AskForBudgetAsync("u", season.Id));
        Assert.Equal("Mövsümün bu yarısında artıq büdcə istəmisiniz.", again.Message);

        // The winter half is a new chance.
        season.CurrentWeek = TransferWindowRules.WinterOpensAt(38);
        await db.SaveChangesAsync();
        Assert.Null((await office.GetAsync("u", season.Id)).Board.BudgetAskBlocked);
    }

    [Fact]
    public async Task ARefusalStillUsesUpTheRequest()
    {
        var (db, season, club) = await OfficeAsync(confidence: 40, budget: 2_000_000m);
        using var _ = db;
        var office = new ClubOfficeService(db, new StandingsCalculator());

        var answer = await office.AskForBudgetAsync("u", season.Id);

        Assert.False(answer.Granted);
        Assert.Equal(2_000_000m, club.Budget);
        Assert.Equal(40 - BoardBudget.RefusedCost, season.BoardConfidence);
        Assert.NotNull(answer.Office.Board.BudgetAskBlocked);
    }

    private static async Task<(TestDbContext Db, Season Season, Team Club)> OfficeAsync(int confidence, decimal budget)
    {
        var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "u", Name = "s", GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow, CurrentWeek = 3, Year = 2, BoardConfidence = confidence
        };
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        club.SeasonId = season.Id;
        club.Country = "England";
        club.Budget = budget;
        club.WeeklyIncome = Income;
        season.UserTeamId = club.Id;
        var league = new Competition
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, Name = "Liqa", Kind = CompetitionKind.League,
            Country = "England", Division = 1, TeamCount = 20
        };
        league.Entries.Add(new CompetitionEntry { Id = Guid.NewGuid(), CompetitionId = league.Id, TeamId = club.Id });

        db.Seasons.Add(season);
        db.Teams.Add(club);
        db.Competitions.Add(league);
        await db.SaveChangesAsync();
        return (db, season, club);
    }
}
