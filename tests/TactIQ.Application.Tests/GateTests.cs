using TactIQ.Application.Finances;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

/// <summary>
/// A quarter of a club's income comes at the gate of its home matches: the
/// same money over a season at an ordinary crowd, more for a side that wins
/// and for big nights.
/// </summary>
public class GateTests
{
    [Theory]
    [InlineData(20, 46)]
    [InlineData(18, 48)]
    [InlineData(24, 48)]
    public void ASeasonAtAnOrdinaryCrowdTakesWhatTheWeekNoLongerPays(int teams, int weeks)
    {
        const decimal income = 1_000_000m;
        var homeMatches = teams - 1;

        var gate = Gate.FullHouse(income, teams, weeks) * (decimal)Gate.ExpectedFill * homeMatches;

        Assert.Equal(income * Gate.Share * weeks, Math.Round(gate));
        // A quarter at the gate and 13% through the sponsor's deal.
        Assert.Equal(620_000m, Gate.Weekly(income));
    }

    [Fact]
    public void AWinningSideAndABigVisitorFillTheGround()
    {
        var ordinary = Gate.Fill(Gate.AveragePointsPerGame, 75, 75);
        var winning = Gate.Fill(2.5, 75, 75);
        var losing = Gate.Fill(0.5, 75, 75);
        var bigVisitor = Gate.Fill(Gate.AveragePointsPerGame, 75, 82);

        Assert.Equal(Gate.ExpectedFill, ordinary, 6);
        Assert.True(winning > ordinary && ordinary > losing);
        Assert.Equal(Gate.ExpectedFill + Gate.BigVisitorFill, bigVisitor, 6);
        Assert.Equal(1.0, Gate.Fill(3.0, 70, 90));
        Assert.Equal(Gate.ExpectedFill, Gate.Fill(null, 75, 75), 6);
    }

    [Fact]
    public void AEuropeanNightIsDearerThanALeagueMatch()
    {
        var league = Gate.Receipts(1_000_000m, 0.9, CompetitionKind.League);
        var europe = Gate.Receipts(1_000_000m, 0.9, CompetitionKind.ChampionsLeague);

        Assert.Equal(900_000m, league);
        Assert.Equal(1_125_000m, europe);
    }

    [Fact]
    public async Task TheHomeClubIsPaidOnceForEachMatchItHasPlayed()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow };
        var home = Club("Home", season.Id);
        var away = Club("Away", season.Id);
        var league = new Competition
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, Name = "Liqa", Kind = CompetitionKind.League,
            Country = "England", Division = 1, TeamCount = 20
        };
        var played = Fixture(league, home, away, week: 1, played: true);
        var later = Fixture(league, home, away, week: 2, played: false);

        db.Seasons.Add(season);
        db.Teams.AddRange(home, away);
        db.Competitions.Add(league);
        db.Matches.AddRange(played, later);
        await db.SaveChangesAsync();

        var accounts = new ClubAccounts(db);
        var weekly = Gate.Weekly(home.WeeklyIncome);
        var expected = Gate.Receipts(
            Gate.FullHouse(home.WeeklyIncome, 20, 38),
            Gate.Fill(1.0, 75, 75), // a draw: one point from one game
            CompetitionKind.League);

        await accounts.PayWeekAsync(season.Id, default);
        await db.SaveChangesAsync();
        Assert.Equal(expected, played.GateReceipts);
        Assert.Equal(1_000_000m + weekly + expected, home.Budget);
        Assert.Equal(1_000_000m + weekly, away.Budget);
        Assert.Null(later.GateReceipts);

        // Paid once: the next week pays only the weekly part, until the
        // second match is played; then its gate comes with the week after.
        await accounts.PayWeekAsync(season.Id, default);
        await db.SaveChangesAsync();
        Assert.Equal(1_000_000m + 2 * weekly + expected, home.Budget);

        later.IsPlayed = true;
        await db.SaveChangesAsync();
        await accounts.TakeGatesAsync(season.Id, default);
        Assert.NotNull(later.GateReceipts);
        Assert.True(later.GateReceipts > 0);
    }

    private static Team Club(string name, Guid seasonId)
    {
        var club = TestTeamFactory.CreateWithBench(name, 75);
        club.SeasonId = seasonId;
        club.Country = "England";
        club.Division = 1;
        club.Budget = 1_000_000m;
        club.WeeklyIncome = 400_000m;
        foreach (var p in club.Players)
            p.Wage = 0m;
        return club;
    }

    private static Match Fixture(Competition league, Team home, Team away, int week, bool played) => new()
    {
        Id = Guid.NewGuid(),
        CompetitionId = league.Id,
        HomeTeamId = home.Id,
        AwayTeamId = away.Id,
        WeekNumber = week,
        Day = 6,
        IsPlayed = played,
        HomeGoals = 1,
        AwayGoals = 1
    };
}
