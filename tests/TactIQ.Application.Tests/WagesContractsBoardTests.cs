using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Finances;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class WagesTests
{
    [Fact]
    public void APremierLeagueRegularIsPaidAboutSeventyFiveThousandAWeek() =>
        Assert.InRange(Wages.WeeklyFor(75, 26, "England"), 70_000m, 85_000m);

    [Fact]
    public void PayRisesSteeplyWithLevel() =>
        Assert.True(Wages.WeeklyFor(85, 26, "England") > 3.5m * Wages.WeeklyFor(75, 26, "England"));

    [Fact]
    public void TheSameLevelIsPaidLessInASmallerLeague()
    {
        var england = Wages.WeeklyFor(78, 26, "England");
        var spain = Wages.WeeklyFor(78, 26, "Spain");
        var denmark = Wages.WeeklyFor(78, 26, "Denmark");

        Assert.True(england > spain);
        Assert.True(spain > denmark);
    }

    [Fact]
    public void AYoungsterOnHisFirstContractIsPaidLess()
    {
        var young = Wages.WeeklyFor(78, Wages.YouthAge, "England");
        var grown = Wages.WeeklyFor(78, Wages.YouthAge + 1, "England");

        Assert.InRange((double)(young / grown), 0.55, 0.65);
    }

    [Fact]
    public void NobodyIsPaidBelowTheMinimum() =>
        Assert.Equal(Wages.MinimumWeekly, Wages.WeeklyFor(40, 30, "Denmark"));

    [Fact]
    public void AClubStartsOutEarningALittleMoreThanItPays() =>
        Assert.Equal(1_100_000m, Wages.StartingIncome(1_000_000m));

    [Fact]
    public void BeatingExpectationsRaisesIncomeAndFallingShortLowersIt()
    {
        Assert.True(Wages.IncomeAfter(1_000_000m, expected: 10, finished: 3, teamCount: 20) > 1_000_000m);
        Assert.True(Wages.IncomeAfter(1_000_000m, expected: 3, finished: 10, teamCount: 20) < 1_000_000m);
    }

    [Fact]
    public void AClubThatFinishesWhereExpectedEarnsTheSame() =>
        Assert.Equal(1_000_000m, Wages.IncomeAfter(1_000_000m, expected: 20, finished: 20, teamCount: 20));

    [Fact]
    public void NoSeasonMovesIncomeByMoreThanFivePerCent()
    {
        Assert.Equal(1_050_000m, Wages.IncomeAfter(1_000_000m, expected: 20, finished: 1, teamCount: 20));
        Assert.Equal(950_000m, Wages.IncomeAfter(1_000_000m, expected: 1, finished: 20, teamCount: 20));
    }

    [Fact]
    public void AClubWithNoExpectationKeepsItsIncome() =>
        Assert.Equal(1_000_000m, Wages.IncomeAfter(1_000_000m, expected: 0, finished: 1, teamCount: 20));

    [Fact]
    public void TheStrongestElevenIsExpectedToFinishFirst()
    {
        var strong = TestTeamFactory.Create("Strong", 80);
        var weak = TestTeamFactory.Create("Weak", 60);
        var middle = TestTeamFactory.Create("Middle", 70);

        var expected = Wages.ExpectedFinishes([weak, strong, middle]);

        Assert.Equal(1, expected[strong.Id]);
        Assert.Equal(2, expected[middle.Id]);
        Assert.Equal(3, expected[weak.Id]);
    }
}

public class ContractsTests
{
    [Theory]
    [InlineData(19, 3, 5)]
    [InlineData(26, 2, 4)]
    [InlineData(31, 1, 2)]
    [InlineData(35, 1, 1)]
    public void ASeededContractsLengthFollowsAge(int age, int low, int high)
    {
        foreach (var name in new[] { "Ali", "Bekir", "Cavid", "Dunya", "Emin", "Fuad", "Gunel" })
            Assert.InRange(Contracts.InitialYears(age, name), low, high);
    }

    [Fact]
    public void TheSameSaveAlwaysStartsWithTheSameContracts() =>
        Assert.Equal(Contracts.InitialYears(24, "Haaland"), Contracts.InitialYears(24, "Haaland"));

    [Fact]
    public void AContractsLengthIsSpreadAcrossASquad()
    {
        var lengths = Enumerable.Range(0, 40).Select(i => Contracts.InitialYears(20, $"Player {i}")).ToHashSet();
        Assert.Equal([3, 4, 5], lengths.Order());
    }

    [Fact]
    public void OlderPlayersSignShorterDeals()
    {
        Assert.Equal(5, Contracts.NewYears(21));
        Assert.True(Contracts.NewYears(29) < Contracts.NewYears(25));
        Assert.Equal(1, Contracts.NewYears(Contracts.OneYearAge));
        Assert.Equal(1, Contracts.MaxYears(Contracts.OneYearAge));
    }

    [Fact]
    public void AnUnhappyPlayerAsksForMoreToStay()
    {
        var content = new Player { Overall = 78, Age = 26, Morale = 70 };
        var unhappy = new Player { Overall = 78, Age = 26, Morale = 45 };

        Assert.Equal(Wages.WeeklyFor(content, "England"), Contracts.Demand(content, "England"));
        Assert.True(Contracts.Demand(unhappy, "England") > Contracts.Demand(content, "England"));
    }

    [Fact]
    public void AVeryUnhappyPlayerWillNotTalk()
    {
        Assert.False(Contracts.WillTalk(new Player { Morale = Contracts.RefusesBelowMorale - 1 }));
        Assert.True(Contracts.WillTalk(new Player { Morale = Contracts.RefusesBelowMorale }));
    }

    [Fact]
    public void SigningForAClubSetsTheGoingWageAndTheUsualLength()
    {
        var player = new Player { Overall = 80, Age = 24, Wage = 1m, ContractYears = 1 };

        Contracts.Sign(player, "Spain");

        Assert.Equal(Wages.WeeklyFor(80, 24, "Spain"), player.Wage);
        Assert.Equal(Contracts.NewYears(24), player.ContractYears);
    }
}

public class BoardTests
{
    [Theory]
    [InlineData(1, BoardGoal.Title, 1)]
    [InlineData(3, BoardGoal.TopFour, 4)]
    [InlineData(8, BoardGoal.TopHalf, 10)]
    [InlineData(15, BoardGoal.Survive, 17)]
    public void TheGoalFollowsWhereTheClubIsExpectedToFinish(int expected, BoardGoal goal, int target) =>
        Assert.Equal((goal, target), Board.GoalFor(expected, 20));

    [Fact]
    public void AClubOnTargetWinsTheBoardOverALittle() =>
        Assert.Equal(Board.OnTarget, Board.WeeklyChange(rank: 3, targetRank: 4, inDebt: false));

    [Fact]
    public void FallingShortCostsMoreTheFurtherBelow()
    {
        Assert.Equal(-1, Board.WeeklyChange(rank: 6, targetRank: 4, inDebt: false));
        Assert.Equal(-2, Board.WeeklyChange(rank: 7, targetRank: 4, inDebt: false));
        Assert.Equal(-Board.MostLostInAWeek, Board.WeeklyChange(rank: 15, targetRank: 4, inDebt: false));
    }

    [Fact]
    public void SecondInATitleRaceCostsNothingWeekByWeek()
    {
        Assert.Equal(0, Board.WeeklyChange(rank: 2, targetRank: 1, inDebt: false));
        Assert.Equal(0, Board.WeeklyChange(rank: 5, targetRank: 4, inDebt: false));
        Assert.Equal(-1, Board.WeeklyChange(rank: 3, targetRank: 1, inDebt: false));
    }

    [Fact]
    public void ABudgetInTheRedCostsConfidenceEveryWeek() =>
        Assert.Equal(Board.OnTarget - Board.InDebt, Board.WeeklyChange(rank: 1, targetRank: 4, inDebt: true));

    [Fact]
    public void AManagerIsDismissedAtZeroOrWeakAtTheSeasonsEnd()
    {
        Assert.True(Board.Dismisses(0, seasonEnd: false));
        Assert.False(Board.Dismisses(10, seasonEnd: false));
        Assert.True(Board.Dismisses(Board.SurvivesSeasonEndFrom - 1, seasonEnd: true));
        Assert.False(Board.Dismisses(Board.SurvivesSeasonEndFrom, seasonEnd: true));
    }

    [Fact]
    public void ANewClubMeansAFreshStartWithItsBoard()
    {
        var season = new Season { BoardConfidence = 3, SackedBy = "Old Club" };
        var club = new Team { Id = Guid.NewGuid(), Name = "New Club", ExpectedFinish = 2 };

        Board.Appoint(season, club, teamCount: 18);

        Assert.Equal(club.Id, season.UserTeamId);
        Assert.Null(season.SackedBy);
        Assert.Equal(Board.StartingConfidence, season.BoardConfidence);
        Assert.Equal(BoardGoal.TopFour, season.BoardGoal);
    }
}

public class ContractExpiryTests
{
    private static Team Club(string name, int level, int defenders, int squad = 22)
    {
        var club = TestTeamFactory.Create(name, level);
        club.Players.RemoveAll(p => p.Position == Position.DEF && !p.IsStarter);
        var extra = defenders - club.Players.Count(p => p.Position == Position.DEF);
        for (var i = 0; i < extra; i++)
            club.Players.Add(new Player { Id = Guid.NewGuid(), TeamId = club.Id, Position = Position.DEF, Overall = level });
        while (club.Players.Count < squad)
            club.Players.Add(new Player { Id = Guid.NewGuid(), TeamId = club.Id, Position = Position.MID, Overall = level });
        return club;
    }

    [Fact]
    public void AReleasedPlayerGoesWhereHisPositionIsNeededMost()
    {
        var from = Club("From", 70, defenders: 6);
        var crowded = Club("Crowded", 70, defenders: 9);
        var thin = Club("Thin", 70, defenders: 4);
        var player = new Player { Id = Guid.NewGuid(), Position = Position.DEF, Overall = 70 };

        Assert.Same(thin, ContractExpiry.Destination(player, from, [from, crowded, thin], userTeamId: null));
    }

    [Fact]
    public void HeOnlyJoinsAClubWhoseLevelHeFits()
    {
        var from = Club("From", 70, defenders: 6);
        var tooStrong = Club("Too strong", 85, defenders: 4);
        var player = new Player { Id = Guid.NewGuid(), Position = Position.DEF, Overall = 70 };

        Assert.Null(ContractExpiry.Destination(player, from, [from, tooStrong], userTeamId: null));
    }

    [Fact]
    public void NeitherTheManagersClubNorAFullSquadTakesHim()
    {
        var from = Club("From", 70, defenders: 6);
        var managers = Club("Manager's", 70, defenders: 4);
        var full = Club("Full", 70, defenders: 4, squad: SquadLimits.MaximumSquad);
        var player = new Player { Id = Guid.NewGuid(), Position = Position.DEF, Overall = 70 };

        Assert.Null(ContractExpiry.Destination(player, from, [from, managers, full], managers.Id));
    }
}

public class ClubMoneyTests
{
    [Fact]
    public async Task EachWeekAClubTakesTheWeeklyPartOfItsIncomeAndPaysItsPlayers()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow };
        var club = TestTeamFactory.CreateWithBench("Klub", 75);
        club.SeasonId = season.Id;
        club.Budget = 10_000_000m;
        club.WeeklyIncome = 500_000m;
        foreach (var player in club.Players)
            player.Wage = 20_000m;

        db.Seasons.Add(season);
        db.Teams.Add(club);
        await db.SaveChangesAsync();

        await new ClubAccounts(db).PayWeekAsync(season.Id, default);

        // No match played, so no gate: three quarters of the income come weekly.
        var bill = 20_000m * club.Players.Count;
        Assert.Equal(10_000_000m + 310_000m - bill, club.Budget);
    }

    [Fact]
    public void AComputerClubWillNotTakeOnAWageItCannotPay()
    {
        var buyer = TestTeamFactory.CreateWithBench("Buyer", 70);
        foreach (var p in buyer.Players)
            p.Wage = 10_000m;
        buyer.WeeklyIncome = Wages.WageBill(buyer.Players);
        buyer.Budget = 1_000_000m;
        buyer.Country = "England";

        var star = new Player { Overall = 88, Age = 27 };

        Assert.False(AiTransferPolicy.CanAffordWages(buyer, star, fee: 0m, weeksLeft: 30));

        buyer.Budget = 1_000_000_000m;
        Assert.True(AiTransferPolicy.CanAffordWages(buyer, star, fee: 0m, weeksLeft: 30));
    }
}

public class ContractRolloverTests
{
    [Fact]
    public async Task AManagersPlayerOnHisLastYearLeavesForNothing()
    {
        using var world = new CareerWorld();
        var mine = world.Clubs[0];
        var leaving = mine.Players.First(p => !p.IsStarter && p.Position == Position.MID);
        leaving.ContractYears = 1;
        await world.Db.SaveChangesAsync();

        var summary = await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        Assert.DoesNotContain(await world.Db.Players.Where(p => p.TeamId == mine.Id).ToListAsync(), p => p.Id == leaving.Id);
        Assert.Contains(summary.Released, r => r.Name == leaving.Name);

        var move = await world.Db.Transfers.SingleOrDefaultAsync(t => t.PlayerId == leaving.Id);
        if (move is not null)
        {
            Assert.Equal(0m, move.Amount);
            Assert.Equal(mine.Id, move.FromTeamId);
            Assert.Equal(world.Season.Year, move.Year);
        }
    }

    [Fact]
    public async Task AComputerClubRenewsAStarterWhoseContractEnds()
    {
        using var world = new CareerWorld();
        var club = world.Clubs[2];
        var starter = club.Players.First(p => p.IsStarter && p.Position == Position.DEF);
        starter.ContractYears = 1;
        starter.Wage = 1m;
        await world.Db.SaveChangesAsync();

        await world.Rollover.AdvanceAsync(world.Season, new Random(2), default);

        var renewed = await world.Db.Players.SingleAsync(p => p.Id == starter.Id);
        Assert.Equal(club.Id, renewed.TeamId);
        Assert.True(renewed.ContractYears > 1);
        Assert.True(renewed.Wage > 1m);
    }

    [Fact]
    public async Task AClubThatBeatsItsExpectationEarnsMoreNextSeason()
    {
        using var world = new CareerWorld();

        // Klub 0 wins the league in the fixture's results; Klub 3 finishes last.
        world.Clubs[0].ExpectedFinish = 4;
        world.Clubs[0].WeeklyIncome = 1_000_000m;
        world.Clubs[3].ExpectedFinish = 1;
        world.Clubs[3].WeeklyIncome = 1_000_000m;
        await world.Db.SaveChangesAsync();

        await world.Rollover.AdvanceAsync(world.Season, new Random(3), default);

        Assert.Equal(1_050_000m, world.Clubs[0].WeeklyIncome);
        Assert.Equal(950_000m, world.Clubs[3].WeeklyIncome);
    }

    [Fact]
    public async Task EveryClubIsGivenAnExpectationForTheNewSeason()
    {
        using var world = new CareerWorld();

        await world.Rollover.AdvanceAsync(world.Season, new Random(4), default);

        Assert.Equal([1, 2, 3, 4], world.Clubs.Select(c => c.ExpectedFinish).Order());
    }

    [Fact]
    public async Task MeetingTheGoalRaisesTheBoardsFaithAndSetsTheNextOne()
    {
        using var world = new CareerWorld();
        world.Season.BoardGoal = BoardGoal.TopHalf;
        world.Season.BoardTargetRank = 2;
        world.Season.BoardConfidence = 50;
        await world.Db.SaveChangesAsync();

        var summary = await world.Rollover.AdvanceAsync(world.Season, new Random(5), default);

        Assert.NotNull(summary.Board);
        Assert.True(summary.Board!.Met);
        Assert.Equal(50 + Board.GoalMet, world.Season.BoardConfidence);
        Assert.False(summary.Board.Dismissed);
        Assert.NotEqual(BoardGoal.None, summary.Board.NextGoal);
        Assert.Equal(world.Clubs[0].Id, world.Season.UserTeamId);
    }

    [Fact]
    public async Task AManagerWhoMissesTheGoalOnThinIceIsDismissed()
    {
        using var world = new CareerWorld();

        // The manager's club finishes first in the fixture; give him the
        // last club instead, so he misses a top-two goal.
        world.Season.UserTeamId = world.Clubs[3].Id;
        world.Season.BoardGoal = BoardGoal.TopFour;
        world.Season.BoardTargetRank = 2;
        world.Season.BoardConfidence = 30;
        await world.Db.SaveChangesAsync();

        var summary = await world.Rollover.AdvanceAsync(world.Season, new Random(6), default);

        Assert.True(summary.Board!.Dismissed);
        Assert.False(summary.Board.Met);
        Assert.Null(world.Season.UserTeamId);
        Assert.Equal(world.Clubs[3].Name, world.Season.SackedBy);

        // Other clubs call, never the one that let him go.
        Assert.NotEmpty(world.Season.JobOffers);
        Assert.DoesNotContain(world.Clubs[3].Id, world.Season.JobOffers);
    }

    [Fact]
    public async Task ADismissedManagerCanTakeAnotherClubMidSeason()
    {
        using var world = new CareerWorld();
        world.Season.UserTeamId = null;
        world.Season.SackedBy = world.Clubs[0].Name;
        world.Season.BoardConfidence = 0;
        world.Season.ManagerReputation = 70;
        world.Season.JobOffers = [world.Clubs[2].Id, world.Clubs[3].Id];
        await world.Db.SaveChangesAsync();

        var service = new Seasons.SeasonService(
            world.Db, new Scheduling.RoundRobinScheduleGenerator(), new Seeding.TeamFactory(new Random(1)),
            new Simulation.MatchEngine(new Random(2)), new StandingsCalculator(), new Statistics.StatisticsCalculator());

        // A club that has not offered him the job will not have him.
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SetUserTeamAsync(CareerWorld.UserId, world.Season.Id, world.Clubs[1].Id));
        Assert.Contains("təklif", refused.Message);

        await service.SetUserTeamAsync(CareerWorld.UserId, world.Season.Id, world.Clubs[2].Id);

        Assert.Equal(world.Clubs[2].Id, world.Season.UserTeamId);
        Assert.Null(world.Season.SackedBy);
        Assert.Equal(Board.StartingConfidence, world.Season.BoardConfidence);
        // Taking a job clears the table, and his name stays what it was.
        Assert.Empty(world.Season.JobOffers);
        Assert.Equal(70, world.Season.ManagerReputation);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SetUserTeamAsync(CareerWorld.UserId, world.Season.Id, world.Clubs[1].Id));
    }
}

public class ContractRenewalTests
{
    private static async Task<(TestDbContext Db, Season Season, Team Club)> OfficeAsync()
    {
        var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "manager", Name = "s",
            GameMode = GameMode.ManagerMode, CreatedAt = DateTime.UtcNow
        };
        var club = TestTeamFactory.CreateWithBench("Mine", 75);
        club.SeasonId = season.Id;
        club.Country = "England";
        season.UserTeamId = club.Id;

        db.Seasons.Add(season);
        db.Teams.Add(club);
        await db.SaveChangesAsync();
        return (db, season, club);
    }

    [Fact]
    public async Task RenewingPaysWhatThePlayerAsksForTheNewLength()
    {
        var (db, season, club) = await OfficeAsync();
        using var _ = db;
        var player = club.Players[0];
        player.ContractYears = 1;
        player.Morale = 70;
        await db.SaveChangesAsync();

        var office = new ClubOfficeService(db, new StandingsCalculator());
        var result = await office.RenewAsync("manager", season.Id, player.Id, years: 3);

        Assert.Equal(4, result.ContractYears);
        Assert.Equal(Wages.WeeklyFor(player, "England"), result.Wage);
        Assert.Equal(4, player.ContractYears);
    }

    [Fact]
    public async Task APlayerAwayOnLoanIsRenewedByHisClubAndABorrowedOneIsNot()
    {
        var (db, season, club) = await OfficeAsync();
        using var _ = db;
        var host = TestTeamFactory.CreateWithBench("Host", 72);
        host.SeasonId = season.Id;
        host.Country = "England";
        db.Teams.Add(host);

        var lent = club.Players.Last(p => !p.IsStarter);
        lent.ContractYears = 1;
        lent.Morale = 70;
        Transfers.Loans.Lend(lent, club, host);

        var borrowed = host.Players.Last(p => !p.IsStarter && p.Id != lent.Id);
        borrowed.Morale = 70;
        Transfers.Loans.Lend(borrowed, host, club);
        await db.SaveChangesAsync();

        var office = new ClubOfficeService(db, new StandingsCalculator());
        var listed = (await office.GetAsync("manager", season.Id)).Contracts.Select(c => c.PlayerId).ToList();
        Assert.Contains(lent.Id, listed);
        Assert.DoesNotContain(borrowed.Id, listed);

        var renewed = await office.RenewAsync("manager", season.Id, lent.Id, years: 2);
        Assert.Equal(3, renewed.ContractYears);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            office.RenewAsync("manager", season.Id, borrowed.Id, years: 2));
    }

    [Fact]
    public async Task AnUnhappyPlayerRefusesToRenew()
    {
        var (db, season, club) = await OfficeAsync();
        using var _ = db;
        var player = club.Players[0];
        player.Morale = Contracts.RefusesBelowMorale - 5;
        await db.SaveChangesAsync();

        var office = new ClubOfficeService(db, new StandingsCalculator());
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            office.RenewAsync("manager", season.Id, player.Id, years: 2));

        Assert.Contains("narazıdır", error.Message);
    }

    [Fact]
    public async Task AVeteranSignsForOneYearOnly()
    {
        var (db, season, club) = await OfficeAsync();
        using var _ = db;
        var player = club.Players[0];
        player.Age = Contracts.OneYearAge;
        player.ContractYears = 1;
        await db.SaveChangesAsync();

        var office = new ClubOfficeService(db, new StandingsCalculator());
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            office.RenewAsync("manager", season.Id, player.Id, years: 2));

        var result = await office.RenewAsync("manager", season.Id, player.Id, years: 1);
        Assert.Equal(2, result.ContractYears);
    }

    [Fact]
    public async Task TheOfficeShowsTheBooksAndTheContractsRunningOutFirst()
    {
        var (db, season, club) = await OfficeAsync();
        using var _ = db;
        foreach (var p in club.Players)
        {
            p.Wage = 10_000m;
            p.ContractYears = 3;
        }
        club.Players[5].ContractYears = 1;
        club.WeeklyIncome = 300_000m;
        await db.SaveChangesAsync();

        var office = await new ClubOfficeService(db, new StandingsCalculator()).GetAsync("manager", season.Id);

        Assert.Equal(10_000m * club.Players.Count, office.Finances!.WageBill);
        Assert.Equal(186_000m, office.Finances.WeeklyIncome);
        Assert.Equal(186_000m - 10_000m * club.Players.Count, office.Finances.WeeklyNet);
        Assert.Equal(club.Players[5].Id, office.Contracts[0].PlayerId);
    }
}
