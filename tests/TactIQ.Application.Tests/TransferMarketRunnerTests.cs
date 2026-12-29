using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class TransferMarketRunnerTests
{
    private const string UserId = "manager-1";
    private const int LeagueTeams = 20;
    private static int TotalWeeks => 2 * (LeagueTeams - 1);

    /// <summary>
    /// A league of clubs of differing strength, so there is business worth
    /// doing: a strong club with money, a weak one with players it can spare.
    /// </summary>
    /// <param name="pastSeason">
    /// Whether the save has a season behind it. A new save's first summer is
    /// left alone, since its squads are that summer's real ones.
    /// </param>
    private static (TestDbContext Db, Season Season, List<Team> Clubs) League(
        int week = 0, bool withManager = true, bool pastSeason = true)
    {
        var db = TestDbContext.Create();

        var season = new Season
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            Name = "Test",
            GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow,
            CurrentWeek = week
        };

        var clubs = new List<Team>();

        for (var i = 0; i < 8; i++)
        {
            var level = 84 - i * 3;
            var club = new Team
            {
                Id = Guid.NewGuid(),
                SeasonId = season.Id,
                Name = $"Klub {i}",
                Country = "England",
                Budget = 60_000_000m,
                Formation = "4-4-2"
            };

            // A 4-4-2: the first players in each line start, in the shape's
            // roles, and the rest cover the same jobs from the bench.
            var layout = new[]
            {
                (Position.GK, 3, new[] { PlayerRole.GK }, 1),
                (Position.DEF, 7, new[] { PlayerRole.LB, PlayerRole.CB, PlayerRole.CB, PlayerRole.RB }, 4),
                (Position.MID, 6, new[] { PlayerRole.LM, PlayerRole.CM, PlayerRole.CM, PlayerRole.RM }, 4),
                (Position.FWD, 5, new[] { PlayerRole.ST, PlayerRole.ST }, 2)
            };

            var slot = 1;
            foreach (var (position, count, roles, starters) in layout)
            {
                for (var n = 0; n < count; n++)
                    club.Players.Add(new Player
                    {
                        Id = Guid.NewGuid(),
                        TeamId = club.Id,
                        Name = $"K{i} {position}{n}",
                        Position = position,
                        Role = roles[n % roles.Length],
                        ShirtNumber = club.Players.Count + 1,
                        Age = 25,
                        Nationality = "Test",
                        Overall = level - n,
                        Pace = 70, Shooting = 70, Passing = 70,
                        Dribbling = 70, Defending = 70, Physical = 70,
                        IsStarter = n < starters,
                        LineupSlot = n < starters ? slot++ : 0
                    });
            }

            clubs.Add(club);
        }

        if (withManager)
            season.UserTeamId = clubs[0].Id;

        db.Seasons.Add(season);
        db.Teams.AddRange(clubs);
        if (pastSeason)
            db.SeasonRecords.Add(new SeasonRecord
            {
                Id = Guid.NewGuid(),
                SeasonId = season.Id,
                Year = 2026,
                CompetitionName = "Liqa",
                RecordedAt = DateTime.UtcNow
            });
        db.Competitions.Add(new Competition
        {
            Id = Guid.NewGuid(),
            SeasonId = season.Id,
            Name = "Liqa",
            Country = "England",
            Kind = CompetitionKind.League,
            TeamCount = LeagueTeams,
            CurrentWeek = Math.Max(1, week)
        });
        db.SaveChanges();

        return (db, season, clubs);
    }

    [Fact]
    public async Task ClubsDoBusinessWithEachOtherWhileTheWindowIsOpen()
    {
        var (db, season, _) = League();
        using var _db = db;

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(1), default);

        Assert.NotEmpty(await db.Transfers.ToListAsync());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task InTheWinterAClubReplacesARegularOutForMonths(int seed)
    {
        var (db, season, clubs) = League(week: TransferWindowRules.WinterOpensAt(TotalWeeks));
        using var _db = db;
        var club = clubs[3];
        var injured = club.Players.Single(p => p.Name == "K3 DEF0");
        injured.MatchesInjured = 12;
        // No deputy close enough: the bench defenders are far below him.
        foreach (var deputy in club.Players.Where(p => p.Position == Position.DEF && p.Name is not ("K3 DEF0" or "K3 DEF1" or "K3 DEF2")))
            deputy.Overall = 60;
        await db.SaveChangesAsync();

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(seed), default);

        var signings = await db.Transfers.Where(t => t.ToTeamId == club.Id).ToListAsync();
        var players = await db.Players.Where(p => signings.Select(t => t.PlayerId).Contains(p.Id)).ToListAsync();
        Assert.Contains(players, p => p.Position == Position.DEF && p.Overall >= injured.Overall - AiTransferPolicy.ReplacementMargin);
    }

    [Fact]
    public async Task NothingMovesWhileTheWindowIsShut()
    {
        var (db, season, _) = League(week: 8);
        using var _db = db;

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(1), default);

        Assert.Empty(await db.Transfers.ToListAsync());
    }

    [Fact]
    public async Task EveryTransferMovesTheMoneyAsWellAsThePlayer()
    {
        var (db, season, clubs) = League();
        using var _db = db;

        var before = clubs.ToDictionary(c => c.Id, c => c.Budget);

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(5), default);

        var moves = await db.Transfers.ToListAsync();
        Assert.NotEmpty(moves);

        // A club may buy and sell in the same window: its budget moves by what
        // it took in less what it paid out, and nobody spends money it lacks.
        foreach (var club in clubs)
        {
            var received = moves.Where(m => m.FromTeamId == club.Id).Sum(m => m.Amount);
            var paid = moves.Where(m => m.ToTeamId == club.Id).Sum(m => m.Amount);

            Assert.Equal(before[club.Id] + received - paid, club.Budget);
            Assert.True(club.Budget >= 0);
        }
    }

    [Fact]
    public async Task NoClubIsLeftUnableToFieldASide()
    {
        var (db, season, _) = League();
        using var _db = db;

        var runner = new TransferMarketRunner(db);
        var random = new Random(11);

        // Run both weeks of the summer window, so the squads are churned.
        for (var week = 0; week <= TransferWindowRules.SummerLastWeek; week++)
        {
            season.CurrentWeek = week;
            await runner.RunWeekAsync(season, TotalWeeks, random, default);
        }

        var squads = await db.Players
            .GroupBy(p => p.TeamId)
            .Select(g => new { TeamId = g.Key, Size = g.Count() })
            .ToListAsync();

        Assert.All(squads, squad => Assert.True(
            squad.Size >= SquadLimits.MinimumSquad,
            $"A club was left with {squad.Size} players."));
    }

    [Fact]
    public async Task ClubsComeInForTheManagersPlayers()
    {
        var (db, season, clubs) = League();
        using var _db = db;

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(3), default);

        var mine = clubs[0].Id;
        var approaches = await db.TransferOffers
            .Where(o => o.FromTeamId == mine && o.Status == OfferStatus.Pending)
            .ToListAsync();

        Assert.NotEmpty(approaches);

        // A bid the manager is meant to answer is left open, and is for one of
        // his own players.
        var wanted = await db.Players.FindAsync(approaches[0].PlayerId);
        Assert.Equal(mine, wanted!.TeamId);
    }

    [Fact]
    public async Task TheManagersOwnSquadIsNeverSoldOutFromUnderHim()
    {
        var (db, season, clubs) = League();
        using var _db = db;

        var mine = clubs[0].Id;
        var before = await db.Players.CountAsync(p => p.TeamId == mine);

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(9), default);

        // Clubs may bid, but only the manager can agree to a sale.
        Assert.Equal(before, await db.Players.CountAsync(p => p.TeamId == mine));
    }

    /// <summary>Writes every one of the manager's players down as bought for this fee in this year.</summary>
    private static void BoughtEveryone(TestDbContext db, Season season, Team mine, decimal fee, int year)
    {
        foreach (var player in mine.Players)
            db.Transfers.Add(new Transfer
            {
                Id = Guid.NewGuid(),
                SeasonId = season.Id,
                PlayerId = player.Id,
                PlayerName = player.Name,
                FromTeamId = Guid.NewGuid(),
                FromTeamName = "Ucuz liqa",
                ToTeamId = mine.Id,
                ToTeamName = mine.Name,
                Amount = fee,
                Year = year,
                Window = TransferWindow.Summer,
                CompletedAt = DateTime.UtcNow
            });

        db.SaveChanges();
    }

    [Fact]
    public async Task NoClubBidsMoreThanTheManagerPaidForAPlayerThisYear()
    {
        var (db, season, clubs) = League();
        using var _db = db;

        const decimal fee = 500_000m;
        BoughtEveryone(db, season, clubs[0], fee, season.Year);

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(3), default);

        var bids = await db.TransferOffers.Where(o => o.FromTeamId == clubs[0].Id).ToListAsync();

        Assert.NotEmpty(bids);
        Assert.All(bids, o => Assert.True(o.Amount <= fee, $"A bid of {o.Amount} for a player bought for {fee}."));
    }

    [Fact]
    public async Task LastYearsSigningIsBidForAtHisPriceInHisNewLeague()
    {
        var (db, season, clubs) = League();
        using var _db = db;

        season.Year = 2;
        const decimal fee = 500_000m;
        BoughtEveryone(db, season, clubs[0], fee, year: 1);

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(3), default);

        var bids = await db.TransferOffers.Where(o => o.FromTeamId == clubs[0].Id).ToListAsync();

        Assert.NotEmpty(bids);
        Assert.Contains(bids, o => o.Amount > fee);
    }

    [Fact]
    public async Task UnansweredBidsLapseWhenTheWindowShuts()
    {
        var (db, season, clubs) = League();
        using var _db = db;

        db.TransferOffers.Add(new TransferOffer
        {
            Id = Guid.NewGuid(),
            SeasonId = season.Id,
            PlayerId = clubs[0].Players[0].Id,
            FromTeamId = clubs[0].Id,
            ToTeamId = clubs[1].Id,
            Amount = 5_000_000m,
            Status = OfferStatus.Pending,
            WeekMade = 0,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        season.CurrentWeek = 8;
        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(1), default);

        var offer = await db.TransferOffers.FirstAsync();
        Assert.Equal(OfferStatus.Expired, offer.Status);
    }

    [Fact]
    public void AClubCoversAThinLineBeforeAnythingElse()
    {
        var (_, _, clubs) = League(withManager: false);
        var club = clubs[3];

        // Down to the floor in goal: two keepers left.
        club.Players.Remove(club.Players.Last(p => p.Position == Position.GK));

        var need = AiTransferPolicy.NeedOf(club, new Random(1));
        var core = (int)Math.Round(club.Players.Where(p => p.IsStarter).Average(p => p.Overall));

        Assert.Equal(new AiTransferPolicy.Need(Position.GK, core - 4, AiTransferPolicy.OldestSigning), need);
    }

    [Fact]
    public void WithNothingThinAClubUpgradesItsWeakestStarter()
    {
        var (_, _, clubs) = League(withManager: false);
        var club = clubs[2];
        var weakest = club.Players.Where(p => p.IsStarter).OrderBy(p => p.Overall).First();

        var need = AiTransferPolicy.NeedOf(club, new Random(1));

        Assert.Equal(
            new AiTransferPolicy.Need(weakest.Position, weakest.Overall + AiTransferPolicy.UpgradeMargin, AiTransferPolicy.OldestSigning),
            need);
    }

    [Fact]
    public void AnAgeingStarterIsSometimesGivenAYoungerSuccessor()
    {
        var (_, _, clubs) = League(withManager: false);
        var club = clubs[2];
        var veteran = club.Players.First(p => p.IsStarter && p.Position == Position.MID);
        veteran.Age = 34;

        var needs = Enumerable.Range(0, 200).Select(seed => AiTransferPolicy.NeedOf(club, new Random(seed))).ToList();

        Assert.Contains(new AiTransferPolicy.Need(Position.MID, veteran.Overall - 1, AiTransferPolicy.SuccessorAge), needs.Cast<AiTransferPolicy.Need>());
    }

    [Fact]
    public void AFullSquadNeedsNothing()
    {
        var (_, _, clubs) = League(withManager: false);
        var club = clubs[1];
        while (club.Players.Count < SquadLimits.MaximumSquad)
            club.Players.Add(new Player { Id = Guid.NewGuid(), Position = Position.MID, Overall = 50 });

        Assert.Null(AiTransferPolicy.NeedOf(club, new Random(1)));
    }

    [Fact]
    public async Task ASigningGoodEnoughForTheSideGoesStraightIntoIt()
    {
        var (db, season, clubs) = League(withManager: false);
        using var _db = db;

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(2), default);

        var moves = await db.Transfers.ToListAsync();
        Assert.NotEmpty(moves);

        // Every club still names an eleven, the buyers and the sellers alike.
        Assert.All(clubs, c => Assert.Equal(11, c.Players.Count(p => p.IsStarter)));

        // A signing better than everyone in his line at the club he ends the
        // window at starts. (He may have been sold on again.)
        foreach (var id in moves.Select(m => m.PlayerId).Distinct())
        {
            var club = clubs.Single(c => c.Players.Any(p => p.Id == id));
            var signing = club.Players.Single(p => p.Id == id);
            if (club.Players.Where(p => p.Position == signing.Position && p.Id != signing.Id).All(p => p.Overall < signing.Overall))
                Assert.True(signing.IsStarter, $"{signing.Name} is the best in his line at {club.Name} but does not start.");
        }
    }

    [Fact]
    public async Task ANewSavesFirstSummerLeavesTheRealSquadsAlone()
    {
        var (db, season, _) = League(withManager: false, pastSeason: false);
        using var _db = db;

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(1), default);

        Assert.Empty(await db.Transfers.ToListAsync());
    }

    [Fact]
    public async Task NoClubSignsMoreThanThreeInAWindow()
    {
        var (db, season, _) = League(withManager: false);
        using var _db = db;

        var random = new Random(4);
        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, random, default);
        season.CurrentWeek = 1;
        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, random, default);

        var signings = (await db.Transfers.ToListAsync()).GroupBy(t => t.ToTeamId).Select(g => g.Count()).ToList();
        Assert.NotEmpty(signings);
        Assert.All(signings, n => Assert.InRange(n, 1, 3));
    }

    [Fact]
    public async Task LastSummersSigningsDoNotCountAgainstThisOne()
    {
        var (db, season, clubs) = League(withManager: false);
        using var _db = db;

        // Every club signed its three last summer; this is the save's next year.
        season.Year = 2;
        foreach (var club in clubs)
            for (var i = 0; i < 3; i++)
                db.Transfers.Add(new Transfer
                {
                    Id = Guid.NewGuid(), SeasonId = season.Id, PlayerId = Guid.NewGuid(),
                    ToTeamId = club.Id, Year = 1, Window = TransferWindow.Summer, CompletedAt = DateTime.UtcNow
                });
        await db.SaveChangesAsync();

        await new TransferMarketRunner(db).RunWeekAsync(season, TotalWeeks, new Random(4), default);

        Assert.True(await db.Transfers.AnyAsync(t => t.Year == 2), "nobody could sign in the new summer");
    }
}
