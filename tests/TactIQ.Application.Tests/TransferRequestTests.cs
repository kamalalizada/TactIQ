using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Finances;
using TactIQ.Application.News;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class TransferRequestTests
{
    private static Player Unhappy(int morale = 30) => new()
    {
        Id = Guid.NewGuid(), TeamId = Guid.NewGuid(), Name = "Sulking", Position = Position.MID,
        Overall = 80, Age = 26, Morale = morale
    };

    [Fact]
    public void AnUnhappyRegularAsksToLeaveInTheFourthWeek()
    {
        var player = Unhappy();

        for (var week = 1; week < TransferRequests.WeeksBeforeRequest; week++)
            Assert.Equal(TransferRequests.Change.None, TransferRequests.Week(player, expectsToPlay: true));

        Assert.Equal(TransferRequests.Change.Requested, TransferRequests.Week(player, expectsToPlay: true));
        Assert.True(player.HasRequestedTransfer);
        Assert.Equal(player.TeamId, player.TransferRequestClubId);
    }

    [Fact]
    public void AGoodWeekStartsTheCountAgain()
    {
        var player = Unhappy();
        TransferRequests.Week(player, true);
        TransferRequests.Week(player, true);

        player.Morale = TransferRequests.UnhappyMorale;
        TransferRequests.Week(player, true);
        Assert.Equal(0, player.WeeksUnhappy);

        player.Morale = 30;
        for (var week = 1; week < TransferRequests.WeeksBeforeRequest; week++)
            TransferRequests.Week(player, true);
        Assert.False(player.HasRequestedTransfer);
    }

    [Fact]
    public void AYoungsterAtTheBackOfTheQueueDoesNotAsk()
    {
        var player = Unhappy(morale: 10);

        for (var week = 0; week < 10; week++)
            TransferRequests.Week(player, expectsToPlay: false);

        Assert.False(player.HasRequestedTransfer);
        Assert.Equal(10, player.WeeksUnhappy);
    }

    [Fact]
    public void APlayerOnLoanDoesNotAskTheClubHeIsBorrowedBy()
    {
        var player = Unhappy();
        player.LoanedFromTeamId = Guid.NewGuid();

        for (var week = 0; week < 6; week++)
            TransferRequests.Week(player, expectsToPlay: true);

        Assert.False(player.HasRequestedTransfer);
    }

    [Fact]
    public void HeTakesItBackOnceHeIsContentAndNotBefore()
    {
        var player = Unhappy();
        player.TransferRequestClubId = player.TeamId;

        player.Morale = TransferRequests.ContentMorale - 1;
        Assert.Equal(TransferRequests.Change.None, TransferRequests.Week(player, true));
        Assert.True(player.HasRequestedTransfer);

        player.Morale = TransferRequests.ContentMorale;
        Assert.Equal(TransferRequests.Change.Withdrawn, TransferRequests.Week(player, true));
        Assert.False(player.HasRequestedTransfer);
        Assert.Equal(0, player.WeeksUnhappy);
    }

    [Fact]
    public void ARequestLapsesOnceHeHasMovedOn()
    {
        var player = Unhappy();
        player.TransferRequestClubId = player.TeamId;

        player.TeamId = Guid.NewGuid();

        Assert.False(player.HasRequestedTransfer);
        player.Morale = 60;
        Assert.Equal(TransferRequests.Change.None, TransferRequests.Week(player, true));
        Assert.Null(player.TransferRequestClubId);
    }

    [Fact]
    public void OnlyTheSidesRegularsCountAsExpectingToPlay()
    {
        var club = TestTeamFactory.CreateWithBench("Club", 75);
        foreach (var p in club.Players)
        {
            p.TeamId = club.Id;
            p.Morale = 20;
            p.WeeksUnhappy = TransferRequests.WeeksBeforeRequest - 1;
        }

        TransferRequests.Week(club);

        var ranks = SquadAftermath.PeckingOrder(club.Players);
        foreach (var p in club.Players)
            Assert.Equal(ranks[p.Id] < PlayerSpirit.RotationPlayers, p.HasRequestedTransfer);

        // The second keeper never expects to play, so never asks.
        var keepers = club.Players.Where(p => p.Position == Position.GK).OrderByDescending(p => p.Overall).ToList();
        Assert.True(keepers[0].HasRequestedTransfer);
        Assert.All(keepers.Skip(1), k => Assert.False(k.HasRequestedTransfer));
    }

    [Fact]
    public void HisClubAsksLessForHimAndHeWillNotRenew()
    {
        var club = TestTeamFactory.CreateWithBench("Club", 75);
        var player = club.Players.First(p => p.IsStarter && p.Position == Position.MID);
        foreach (var p in club.Players)
            p.TeamId = club.Id;
        player.Morale = 50;

        var asking = AiTransferPolicy.AskingPrice(player, club);
        Assert.True(Contracts.WillTalk(player));

        player.TransferRequestClubId = club.Id;

        var cut = AiTransferPolicy.AskingPrice(player, club);
        Assert.InRange(cut, asking * TransferRequests.PriceCut - 100_000m, asking * TransferRequests.PriceCut + 100_000m);
        Assert.False(Contracts.WillTalk(player));
    }

    [Fact]
    public void AClubComesInForHimAsAStarterNotOnlyAsAnUpgrade()
    {
        var buyer = TestTeamFactory.CreateWithBench("Buyer", 80);
        var best = buyer.Players.Where(p => p.Position == Position.MID).Max(p => p.Overall);
        var player = Unhappy();

        player.Overall = best - TransferRequests.SuitorReach;
        Assert.True(TransferRequests.Tempts(player, buyer));
        Assert.False(AiTransferPolicy.Wants(player, buyer));

        player.Overall = best - TransferRequests.SuitorReach - 1;
        Assert.False(TransferRequests.Tempts(player, buyer));
    }

    [Fact]
    public async Task APlayerWhoHasAskedToLeaveDrawsABidThatOrdinaryApproachesPassOver()
    {
        var (db, season, clubs) = MarketLeague();
        using var _ = db;
        var mine = clubs[0];

        // The squad's seventh defender: the ordinary approaches go for the
        // two best players a suitor would want, never for him.
        var fringe = mine.Players.Single(p => p.Name == "K0 DEF6");
        fringe.TransferRequestClubId = mine.Id;
        await db.SaveChangesAsync();
        var asking = AiTransferPolicy.AskingPrice(fringe, mine);

        await new TransferMarketRunner(db).RunWeekAsync(season, 38, new Random(5), default);

        var offer = Assert.Single(await db.TransferOffers.Where(o => o.PlayerId == fringe.Id).ToListAsync());
        Assert.Equal(OfferStatus.Pending, offer.Status);
        Assert.InRange(offer.Amount, asking, asking * 1.15m + 100_000m);
    }

    [Fact]
    public async Task WithoutARequestTheSameWeekLeavesHimAlone()
    {
        var (db, season, clubs) = MarketLeague();
        using var _ = db;
        var fringe = clubs[0].Players.Single(p => p.Name == "K0 DEF6");

        await new TransferMarketRunner(db).RunWeekAsync(season, 38, new Random(5), default);

        Assert.False(await db.TransferOffers.AnyAsync(o => o.PlayerId == fringe.Id));
    }

    [Fact]
    public async Task TheFeedReportsARequestAndItsWithdrawal()
    {
        var (db, season, clubs) = MarketLeague();
        using var _ = db;
        var mine = clubs[0];
        var asks = mine.Players.Single(p => p.Name == "K0 MID1");
        var relents = mine.Players.Single(p => p.Name == "K0 FWD1");
        relents.TransferRequestClubId = mine.Id;
        await db.SaveChangesAsync();

        var before = Newsroom.Take(season, await Newsroom.RequestsAtAsync(db, mine.Id, default));
        asks.TransferRequestClubId = mine.Id;
        asks.WeeksUnhappy = 4;
        asks.Morale = 28;
        relents.TransferRequestClubId = null;
        relents.Morale = 57;
        await db.SaveChangesAsync();

        await new Newsroom(db, new StandingsCalculator()).WriteWeekAsync(season, 38, before);

        var feed = await db.NewsItems.Where(n => n.Kind == NewsKind.TransferRequest).ToListAsync();
        Assert.Equal(2, feed.Count);
        var asked = Assert.Single(feed, n => n.Headline == "K0 MID1 klubdan getmək istəyir");
        Assert.StartsWith("Əhvalı 4 həftədir aşağıdır (28).", asked.Body);
        Assert.Contains(feed, n => n.Headline == "K0 FWD1 getmək istəyini geri götürdü");
    }

    /// <summary>
    /// Eight clubs of falling strength, the first the manager's, in an open
    /// summer window of a save with a season behind it.
    /// </summary>
    private static (TestDbContext Db, Season Season, List<Team> Clubs) MarketLeague()
    {
        var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "u", Name = "s", GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow, CurrentWeek = 0, Year = 2
        };

        var clubs = new List<Team>();
        for (var i = 0; i < 8; i++)
        {
            var club = new Team
            {
                Id = Guid.NewGuid(), SeasonId = season.Id, Name = $"Klub {i}", Country = "England",
                Budget = 60_000_000m, Formation = "4-4-2"
            };
            var layout = new[]
            {
                (Position.GK, 3, new[] { PlayerRole.GK }, 1),
                (Position.DEF, 7, new[] { PlayerRole.LB, PlayerRole.CB, PlayerRole.CB, PlayerRole.RB }, 4),
                (Position.MID, 6, new[] { PlayerRole.LM, PlayerRole.CM, PlayerRole.CM, PlayerRole.RM }, 4),
                (Position.FWD, 5, new[] { PlayerRole.ST, PlayerRole.ST }, 2)
            };
            var slot = 1;
            foreach (var (position, count, roles, starters) in layout)
                for (var n = 0; n < count; n++)
                    club.Players.Add(new Player
                    {
                        Id = Guid.NewGuid(), TeamId = club.Id, Name = $"K{i} {position}{n}", Position = position,
                        Role = roles[n % roles.Length], ShirtNumber = club.Players.Count + 1, Age = 25,
                        Nationality = "Test", Overall = 84 - i * 3 - n,
                        Pace = 70, Shooting = 70, Passing = 70, Dribbling = 70, Defending = 70, Physical = 70,
                        IsStarter = n < starters, LineupSlot = n < starters ? slot++ : 0
                    });
            clubs.Add(club);
        }

        season.UserTeamId = clubs[0].Id;
        db.Seasons.Add(season);
        db.Teams.AddRange(clubs);
        db.SeasonRecords.Add(new SeasonRecord
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, Year = 1, CompetitionName = "Liqa", RecordedAt = DateTime.UtcNow
        });
        db.Competitions.Add(new Competition
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, Name = "Liqa", Country = "England",
            Kind = CompetitionKind.League, TeamCount = 20, CurrentWeek = 1
        });
        db.SaveChanges();
        return (db, season, clubs);
    }
}
