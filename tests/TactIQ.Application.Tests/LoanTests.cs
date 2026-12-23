using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>The rules a loan is made under, and what a season of football does for a youngster.</summary>
public class LoanRulesTests
{
    private static Team Club(int level)
    {
        var club = new Team { Id = Guid.NewGuid(), Name = $"Klub {level}", Country = "England" };
        for (var i = 0; i < 20; i++)
        {
            club.Players.Add(new Player
            {
                Id = Guid.NewGuid(),
                TeamId = club.Id,
                Name = $"P{i}",
                Position = (Position)(i % 4),
                Age = 26,
                Overall = level - i % 5,
                IsStarter = i < 11
            });
        }
        return club;
    }

    private static Player Youngster(Team club, int age, int overall, Position position = Position.DEF)
    {
        var player = new Player
        {
            Id = Guid.NewGuid(), TeamId = club.Id, Name = "Gənc", Position = position, Age = age, Overall = overall
        };
        club.Players.Add(player);
        return player;
    }

    [Fact]
    public void AClubLendsAYoungReserveButNotARegularOrAnOlderPlayer()
    {
        var club = Club(80);

        Assert.Null(Loans.WhyOwnerRefuses(Youngster(club, 20, 62), club));
        Assert.Contains("23 yaşa", Loans.WhyOwnerRefuses(Youngster(club, 24, 62), club));
        Assert.Contains("əsas heyətdə", Loans.WhyOwnerRefuses(Youngster(club, 20, 80), club));

        var away = Youngster(club, 19, 60);
        away.LoanedFromTeamId = Guid.NewGuid();
        Assert.Contains("artıq icarədədir", Loans.WhyOwnerRefuses(away, club));
    }

    [Fact]
    public void HeGoesToTheStrongestClubWhoseElevenHeWouldWalkInto()
    {
        var owner = Club(85);
        var strong = Club(80);
        var middle = Club(70);
        var weak = Club(60);
        var manager = Club(65);
        var player = Youngster(owner, 20, 70);

        // He would start for the middle, the weak and the manager's club, not
        // for the strong one; the manager's club is never a computer host.
        var host = Loans.Host(player, owner, [owner, strong, middle, weak, manager], manager.Id);

        Assert.Same(middle, host);
    }

    [Fact]
    public void AClubNeverLendsToASideStrongerThanItself()
    {
        var owner = Club(70);
        var stronger = Club(80);
        var player = Youngster(owner, 20, 78);

        Assert.True(Loans.WouldStart(player, stronger));
        Assert.Null(Loans.Host(player, owner, [owner, stronger], userTeamId: null));
    }

    [Fact]
    public void ALoanMovesHimAndKeepsHisPlaceInTheOwnersSquadCount()
    {
        var owner = Club(80);
        var host = Club(70);
        var player = Youngster(owner, 20, 66);
        var before = owner.Players.Count;

        Loans.Lend(player, owner, host);

        Assert.Equal(host.Id, player.TeamId);
        Assert.Equal(owner.Id, player.LoanedFromTeamId);
        Assert.Equal(before - 1, owner.Players.Count);
        Assert.Equal(1, owner.PlayersOnLoan);
        Assert.Contains(player, host.Players);

        Loans.Return(player, host, owner);

        Assert.Equal(owner.Id, player.TeamId);
        Assert.Null(player.LoanedFromTeamId);
        Assert.Equal(0, owner.PlayersOnLoan);
        Assert.DoesNotContain(player, host.Players);
    }

    [Fact]
    public void PlayersOutOnLoanStillCountTowardsTheSquadCeiling()
    {
        var club = Club(80);
        while (club.Players.Count < SquadLimits.MaximumSquad - 1)
            Youngster(club, 20, 60);

        Assert.Null(SquadLimits.WhyCannotBuy(club));

        club.PlayersOnLoan = 1;

        Assert.NotNull(SquadLimits.WhyCannotBuy(club));
    }

    [Theory]
    [InlineData(20, 70, 25, 1)]
    [InlineData(20, 70, 10, 0)]
    [InlineData(20, 70, 3, -1)]
    [InlineData(23, 70, 0, -1)]
    [InlineData(24, 70, 0, 0)]
    [InlineData(20, 86, 30, 0)]
    public void PlayingTimeShapesHowAYoungPlayerGrows(int age, int overall, int appearances, int expected)
    {
        Assert.Equal(expected, PlayerDevelopment.PlayingTime(age, overall, appearances));
    }

    [Fact]
    public void AYoungsterWhoPlaysGrowsMoreThanOneWhoSitsAndNeitherGoesBackwards()
    {
        var played = 0;
        var sat = 0;

        for (var seed = 0; seed < 300; seed++)
        {
            var regular = new Player { Age = 19, Overall = 68, SeasonAppearances = 30, Position = Position.MID };
            var bench = new Player { Age = 19, Overall = 68, SeasonAppearances = 0, Position = Position.MID };

            PlayerDevelopment.Advance(regular, new Random(seed));
            PlayerDevelopment.Advance(bench, new Random(seed));

            Assert.True(bench.Overall >= 68, "a youngster left out stops growing; he does not get worse");
            played += regular.Overall - 68;
            sat += bench.Overall - 68;
        }

        // Same draws for both: the regular gains one, the bench loses one.
        Assert.Equal(600, played - sat);
    }
}

/// <summary>The manager borrowing and lending, and the season that sends everyone home.</summary>
public class LoanServiceTests
{
    private static Player AddYoungster(CareerWorld world, Team club, int overall, int age = 20)
    {
        var player = new Player
        {
            Id = Guid.NewGuid(),
            TeamId = club.Id,
            Name = $"{club.Name} gənc {overall}",
            Position = Position.DEF,
            Role = PlayerRole.CB,
            Age = age,
            Nationality = "Test",
            Overall = overall,
            Pace = 60, Shooting = 60, Passing = 60, Dribbling = 60, Defending = 60, Physical = 60
        };
        world.Db.Players.Add(player);
        world.Db.SaveChanges();
        return player;
    }

    [Fact]
    public async Task TheManagerBorrowsAReserveForTheSeason()
    {
        using var world = new CareerWorld(finished: false);
        var owner = world.Clubs[1];
        var player = AddYoungster(world, owner, 60);
        var service = new LoanService(world.Db);

        var result = await service.BorrowAsync(CareerWorld.UserId, world.Season.Id, player.Id);

        Assert.True(result.Agreed, result.Message);
        var after = await world.Db.Players.SingleAsync(p => p.Id == player.Id);
        Assert.Equal(world.Clubs[0].Id, after.TeamId);
        Assert.Equal(owner.Id, after.LoanedFromTeamId);
        Assert.Equal(1, (await world.Db.Teams.SingleAsync(t => t.Id == owner.Id)).PlayersOnLoan);
        Assert.True((await world.Db.Transfers.SingleAsync(t => t.PlayerId == player.Id)).IsLoan);

        var loans = await service.GetAsync(CareerWorld.UserId, world.Season.Id);
        Assert.Equal(player.Id, Assert.Single(loans.Borrowed).PlayerId);
        Assert.Empty(loans.Lent);
    }

    [Fact]
    public async Task AClubWillNotLendAPlayerItCountsOn()
    {
        using var world = new CareerWorld(finished: false);
        var star = world.Clubs[1].Players.OrderByDescending(p => p.Overall).First(p => p.Age <= Loans.MaxAge);

        var result = await new LoanService(world.Db).BorrowAsync(CareerWorld.UserId, world.Season.Id, star.Id);

        Assert.False(result.Agreed);
        Assert.Equal(world.Clubs[1].Id, (await world.Db.Players.SingleAsync(p => p.Id == star.Id)).TeamId);
    }

    [Fact]
    public async Task TheManagerLendsAYoungsterToAClubThatWillPlayHim()
    {
        using var world = new CareerWorld(finished: false);
        var mine = world.Clubs[0];
        var player = AddYoungster(world, mine, 66);

        var result = await new LoanService(world.Db).LendAsync(CareerWorld.UserId, world.Season.Id, player.Id);

        Assert.True(result.Agreed, result.Message);
        var after = await world.Db.Players.SingleAsync(p => p.Id == player.Id);
        Assert.Equal(mine.Id, after.LoanedFromTeamId);
        Assert.NotEqual(mine.Id, after.TeamId);
        Assert.Equal(1, (await world.Db.Teams.SingleAsync(t => t.Id == mine.Id)).PlayersOnLoan);
    }

    [Fact]
    public async Task NoLoanIsMadeWhileTheWindowIsShut()
    {
        using var world = new CareerWorld(finished: false);
        var player = AddYoungster(world, world.Clubs[1], 60);
        world.Season.CurrentWeek = 5;
        await world.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new LoanService(world.Db).BorrowAsync(CareerWorld.UserId, world.Season.Id, player.Id));
    }

    [Fact]
    public async Task APlayerOnLoanCannotBeBought()
    {
        using var world = new CareerWorld(finished: false);
        var player = AddYoungster(world, world.Clubs[1], 60);
        Loans.Lend(player, world.Clubs[1], world.Clubs[2]);
        await world.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new TransferService(world.Db).MakeOfferAsync(
                CareerWorld.UserId, world.Season.Id, new MakeOfferRequest(player.Id, 50_000_000m)));
    }

    [Fact]
    public async Task TheSummerSendsEveryLoanHome()
    {
        using var world = new CareerWorld();
        var owner = world.Clubs[1];
        var player = AddYoungster(world, owner, 60);
        Loans.Lend(player, owner, world.Clubs[0]);
        player.SeasonAppearances = 24;
        await world.Db.SaveChangesAsync();

        var summary = await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        var after = await world.Db.Players.SingleAsync(p => p.Id == player.Id);
        Assert.Equal(owner.Id, after.TeamId);
        Assert.Null(after.LoanedFromTeamId);
        Assert.Equal(0, after.SeasonAppearances);
        Assert.Equal(0, (await world.Db.Teams.SingleAsync(t => t.Id == owner.Id)).PlayersOnLoan);

        var back = Assert.Single(summary.Returned!);
        Assert.False(back.BackToUs);
        Assert.Equal(24, back.Appearances);
    }
}

/// <summary>The computer's clubs send their youngsters out too.</summary>
public class AiLoanTests
{
    [Fact]
    public async Task ComputerClubsLendYoungReservesToClubsThatWillStartThem()
    {
        var loans = new List<Transfer>();

        for (var seed = 1; seed <= 10 && loans.Count == 0; seed++)
        {
            using var world = new CareerWorld(finished: false, clubCount: 6);

            // The first summer of a save is left alone, so this is a later one.
            world.Db.SeasonRecords.Add(new SeasonRecord
            {
                Id = Guid.NewGuid(), SeasonId = world.Season.Id, Year = 1, CompetitionName = "Liqa"
            });

            foreach (var club in world.Clubs.Skip(1))
            {
                world.Db.Players.Add(new Player
                {
                    Id = Guid.NewGuid(), TeamId = club.Id, Name = $"{club.Name} gənc", Position = Position.DEF,
                    Role = PlayerRole.CB, Age = 19, Nationality = "Test", Overall = 63,
                    Pace = 60, Shooting = 60, Passing = 60, Dribbling = 60, Defending = 60, Physical = 60
                });
            }

            await world.Db.SaveChangesAsync();

            await new TransferMarketRunner(world.Db).RunWeekAsync(world.Season, 10, new Random(seed), default);

            loans = await world.Db.Transfers.Where(t => t.IsLoan).ToListAsync();

            foreach (var loan in loans)
            {
                var player = await world.Db.Players.SingleAsync(p => p.Id == loan.PlayerId);

                Assert.NotEqual(world.Season.UserTeamId, loan.FromTeamId);
                Assert.NotEqual(world.Season.UserTeamId, loan.ToTeamId);
                Assert.True(player.Age <= Loans.AiMaxAge);
                Assert.Equal(loan.FromTeamId, player.LoanedFromTeamId);
                Assert.Equal(loan.ToTeamId, player.TeamId);
            }
        }

        Assert.NotEmpty(loans);
    }
}
