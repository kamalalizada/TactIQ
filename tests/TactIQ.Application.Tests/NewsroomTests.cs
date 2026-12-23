using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.News;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class NewsroomTests
{
    /// <summary>A two-club league in week <paramref name="week"/>, the first club the manager's.</summary>
    private sealed class World : IDisposable
    {
        public TestDbContext Db { get; } = TestDbContext.Create();
        public Season Season { get; }
        public Team Mine { get; }
        public Team Rival { get; }
        public Team Other { get; }
        public Competition League { get; }

        public World(int week, int teamCount = 20)
        {
            Season = new Season
            {
                Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow,
                GameMode = GameMode.ManagerMode, CurrentWeek = week, Year = 1,
                BoardGoal = BoardGoal.TopHalf, BoardTargetRank = 10, BoardConfidence = 60
            };
            Mine = Club("Mine", 75);
            Rival = Club("Rival", 74);
            Other = Club("Other", 73);
            Season.UserTeamId = Mine.Id;

            League = new Competition
            {
                Id = Guid.NewGuid(), SeasonId = Season.Id, Name = "Premier League", Country = "England",
                Kind = CompetitionKind.League, TeamCount = teamCount
            };
            League.Entries.AddRange(new[] { Mine, Rival }.Select(t =>
                new CompetitionEntry { Id = Guid.NewGuid(), CompetitionId = League.Id, TeamId = t.Id }));

            Db.Seasons.Add(Season);
            Db.Teams.AddRange(Mine, Rival, Other);
            Db.Competitions.Add(League);
            Db.SaveChanges();
        }

        private Team Club(string name, int rating)
        {
            var club = TestTeamFactory.CreateWithBench(name, rating);
            club.SeasonId = Season.Id;
            return club;
        }

        public Match Play(Team home, Team away, int homeGoals, int awayGoals, int week)
        {
            var match = new Match
            {
                Id = Guid.NewGuid(), CompetitionId = League.Id, WeekNumber = week,
                HomeTeamId = home.Id, AwayTeamId = away.Id,
                HomeGoals = homeGoals, AwayGoals = awayGoals, IsPlayed = true
            };
            Db.Matches.Add(match);
            Db.SaveChanges();
            return match;
        }

        public Newsroom Newsroom => new(Db, new StandingsCalculator());

        public Task WriteAsync(Newsroom.Before? before = null, int totalWeeks = 38) =>
            Newsroom.WriteWeekAsync(Season, totalWeeks, before ?? Newsroom.Take(Season));

        public Task<List<NewsItem>> FeedAsync() =>
            Db.NewsItems.OrderBy(n => n.CreatedAt).ToListAsync();

        public void Dispose() => Db.Dispose();
    }

    [Fact]
    public async Task AnInjuryToOneOfHisPlayersIsNewsAndOneElsewhereIsNot()
    {
        using var world = new World(week: 5);
        var match = world.Play(world.Mine, world.Rival, 1, 0, week: 5);
        var hurt = world.Mine.Players.First(p => p.IsStarter && p.Position == Position.MID);
        hurt.MatchesInjured = 3;
        hurt.Injury = InjuryKind.Muscle;
        var theirs = world.Rival.Players.First(p => p.IsStarter);

        world.Db.MatchEvents.AddRange(
            new MatchEvent { Id = Guid.NewGuid(), MatchId = match.Id, Minute = 30, EventType = MatchEventType.Injury, TeamId = world.Mine.Id, PlayerId = hurt.Id },
            new MatchEvent { Id = Guid.NewGuid(), MatchId = match.Id, Minute = 40, EventType = MatchEventType.Injury, TeamId = world.Rival.Id, PlayerId = theirs.Id });
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        var item = Assert.Single(await world.FeedAsync());
        Assert.Equal(NewsKind.Injury, item.Kind);
        Assert.Equal($"{hurt.Name} zədələndi", item.Headline);
        Assert.Equal("Əzələ zədəsi: 3 həftə oynaya bilməyəcək.", item.Body);
        Assert.Equal(world.Mine.Id, item.TeamId);
    }

    [Fact]
    public async Task OnlyDealsOfHisClubAndBigOnesElsewhereAreNews()
    {
        using var world = new World(week: 19);
        Transfer Deal(Team from, Team to, decimal amount, string name) => new()
        {
            Id = Guid.NewGuid(), SeasonId = world.Season.Id, PlayerId = Guid.NewGuid(), PlayerName = name,
            FromTeamId = from.Id, FromTeamName = from.Name, ToTeamId = to.Id, ToTeamName = to.Name,
            Amount = amount, Week = 19, Year = 1, Window = TransferWindow.Winter, CompletedAt = DateTime.UtcNow
        };

        world.Db.Transfers.AddRange(
            Deal(world.Rival, world.Other, 55_000_000m, "Star"),
            Deal(world.Rival, world.Other, 5_000_000m, "Squad Player"),
            Deal(world.Other, world.Mine, 12_500_000m, "New Boy"));
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        var feed = await world.FeedAsync();
        var big = Assert.Single(feed, n => n.Kind == NewsKind.BigTransfer);
        Assert.Equal("Star: Rival → Other", big.Headline);
        Assert.Equal("Transfer haqqı: €55M.", big.Body);
        Assert.Null(big.TeamId);

        var signing = Assert.Single(feed, n => n.Kind == NewsKind.Signing);
        Assert.Equal("Yeni oyunçu: New Boy", signing.Headline);
        Assert.Contains("€12.5M", signing.Body);
        Assert.Equal(world.Mine.Id, signing.TeamId);

        Assert.DoesNotContain(feed, n => n.Headline.Contains("Squad Player"));
    }

    [Fact]
    public async Task DealsTheManagerMadeBetweenTheWeeksAreNewsTooAndLoansReadAsLoans()
    {
        using var world = new World(week: 2);
        Transfer Deal(Team from, Team to, decimal amount, string name, bool loan, int week) => new()
        {
            Id = Guid.NewGuid(), SeasonId = world.Season.Id, PlayerId = Guid.NewGuid(), PlayerName = name,
            FromTeamId = from.Id, FromTeamName = from.Name, ToTeamId = to.Id, ToTeamName = to.Name,
            Amount = amount, Week = week, Year = 1, Window = TransferWindow.Summer, IsLoan = loan,
            CompletedAt = DateTime.UtcNow
        };

        // Made after week 1 was written up, so stamped with week 1.
        world.Db.Transfers.AddRange(
            Deal(world.Rival, world.Mine, 0m, "Borrowed", loan: true, week: 1),
            Deal(world.Mine, world.Other, 0m, "Lent", loan: true, week: 1),
            Deal(world.Other, world.Mine, 8_000_000m, "Bought", loan: false, week: 1),
            Deal(world.Rival, world.Other, 0m, "Elsewhere", loan: true, week: 1));
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        var feed = await world.FeedAsync();
        Assert.Contains(feed, n => n is { Kind: NewsKind.Loan, Headline: "Borrowed icarəyə gəldi" });
        Assert.Contains(feed, n => n is { Kind: NewsKind.Loan, Headline: "Lent icarəyə getdi" });
        Assert.Contains(feed, n => n is { Kind: NewsKind.Signing, Headline: "Yeni oyunçu: Bought" });
        Assert.DoesNotContain(feed, n => n.Headline.Contains("Elsewhere"));
    }

    [Fact]
    public async Task TheBoardSpeaksWhenItsConfidenceCrossesALine()
    {
        using var world = new World(week: 12);
        var before = Newsroom.Take(world.Season);
        world.Season.BoardConfidence = 38;

        await world.WriteAsync(before);

        var item = Assert.Single(await world.FeedAsync());
        Assert.Equal(NewsKind.Board, item.Kind);
        Assert.Equal("İdarə heyəti nəticələrdən narahatdır", item.Headline);
    }

    [Fact]
    public async Task ADismissalIsNewsAndNotAlsoAWarning()
    {
        using var world = new World(week: 14);
        world.Season.BoardConfidence = 10;
        var before = Newsroom.Take(world.Season);
        world.Season.BoardConfidence = 0;
        world.Season.SackedBy = world.Mine.Name;
        world.Season.UserTeamId = null;

        await world.WriteAsync(before);

        var item = Assert.Single(await world.FeedAsync());
        Assert.Equal(NewsKind.Dismissed, item.Kind);
        Assert.Equal("Mine sizi işdən çıxardı", item.Headline);
    }

    [Fact]
    public async Task TheWinterWindowOpensWithAWordOnContractsRunningOut()
    {
        var opens = TransferWindowRules.WinterOpensAt(38);
        using var world = new World(week: opens);
        foreach (var player in world.Mine.Players.Take(3))
            player.ContractYears = 1;
        foreach (var player in world.Mine.Players.Skip(3))
            player.ContractYears = 3;
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        var feed = await world.FeedAsync();
        Assert.Contains(feed, n => n.Kind == NewsKind.Window && n.Headline == "Qış transfer pəncərəsi açıldı");
        var contracts = Assert.Single(feed, n => n.Kind == NewsKind.Contracts);
        Assert.Equal("3 oyunçunun müqaviləsi bu mövsüm bitir", contracts.Headline);
    }

    [Fact]
    public async Task ALeagueChampionIsNamedTheWeekTheLeagueEnds()
    {
        // Two clubs play each other twice: the league is over in week 2.
        using var world = new World(week: 2, teamCount: 2);
        world.Play(world.Mine, world.Rival, 0, 2, week: 1);
        world.Play(world.Rival, world.Mine, 1, 1, week: 2);
        // Both rounds are in, as the week's play leaves a finished league.
        world.League.CurrentWeek = 3;
        await world.Db.SaveChangesAsync();

        await world.WriteAsync(totalWeeks: 2);

        var trophy = Assert.Single(await world.FeedAsync(), n => n.Kind == NewsKind.Trophy);
        Assert.Equal("Rival Premier League çempionu oldu", trophy.Headline);
        Assert.Equal("4 xal, 1 qələbə.", trophy.Body);
        Assert.Null(trophy.TeamId);
    }

    [Fact]
    public async Task TheRoundsBestElevenIsNewsAndNamesHisPlayers()
    {
        using var world = new World(week: 7);
        world.Play(world.Mine, world.Rival, 0, 0, week: 6);
        var match = world.Play(world.Mine, world.Rival, 2, 1, week: 7);

        // Every starter rated by his order, theirs well above ours, but our
        // keeper the best man on the pitch and a substitute's cameo not enough.
        var lines = new List<PlayerStatLine>();
        foreach (var (club, edge) in new[] { (world.Mine, 0.0), (world.Rival, 1.5) })
            lines.AddRange(club.Players.Where(p => p.IsStarter).Select((p, i) => new PlayerStatLine
            {
                PlayerId = p.Id, TeamId = club.Id, Minutes = 90, Started = true,
                Rating = 6.0 + i * 0.1 + edge
            }));
        var keeper = world.Mine.Players.First(p => p.IsStarter && p.Position == Position.GK);
        lines.First(l => l.PlayerId == keeper.Id).Rating = 9.4;
        var cameo = world.Mine.Players.First(p => !p.IsStarter && p.Position == Position.FWD);
        lines.Add(new PlayerStatLine { PlayerId = cameo.Id, TeamId = world.Mine.Id, Minutes = 20, Rating = 9.9 });

        match.StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(new TeamStatLine(), new TeamStatLine(), lines, keeper.Id));
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        var item = Assert.Single(await world.FeedAsync(), n => n.Kind == NewsKind.TeamOfTheWeek);
        Assert.Equal("Həftənin komandası: Premier League, 2. tur", item.Headline);
        Assert.StartsWith($"{keeper.Name}; ", item.Body);
        Assert.Contains($"Ən yüksək reytinq: {keeper.Name} (Mine), 9.4.", item.Body);
        // The rivals field two forwards, so the third is our better striker.
        var striker = world.Mine.Players.Where(p => p.IsStarter && p.Position == Position.FWD)
            .OrderByDescending(p => lines.First(l => l.PlayerId == p.Id).Rating).First();
        Assert.Contains($"Sizin oyunçularınız: {keeper.Name}, {striker.Name}.", item.Body);
        Assert.DoesNotContain(cameo.Name, item.Body);
        Assert.Equal(world.Mine.Id, item.TeamId);
    }

    [Fact]
    public async Task AWeekWithoutALeagueRoundHasNoTeamOfTheWeek()
    {
        using var world = new World(week: 8);
        var match = world.Play(world.Mine, world.Rival, 1, 0, week: 7);
        match.StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(new TeamStatLine(), new TeamStatLine(),
            world.Mine.Players.Where(p => p.IsStarter)
                .Select(p => new PlayerStatLine { PlayerId = p.Id, TeamId = world.Mine.Id, Minutes = 90, Rating = 7.0 }).ToList(),
            null));
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        Assert.DoesNotContain(await world.FeedAsync(), n => n.Kind == NewsKind.TeamOfTheWeek);
    }

    [Fact]
    public async Task HalfwayThroughTheLeagueTheClubsFirstHalfIsNews()
    {
        // Four clubs play six rounds, so the third halves the season.
        using var world = new World(week: 3, teamCount: 4);
        world.Play(world.Mine, world.Rival, 2, 0, week: 1);
        world.Play(world.Rival, world.Mine, 1, 1, week: 2);
        var third = world.Play(world.Mine, world.Rival, 3, 1, week: 3);
        world.Db.Matches.Add(new Match
        {
            Id = Guid.NewGuid(), CompetitionId = world.League.Id, WeekNumber = 4,
            HomeTeamId = world.Rival.Id, AwayTeamId = world.Mine.Id
        });
        var striker = world.Mine.Players.First(p => p.IsStarter && p.Position == Position.FWD);
        third.StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(new TeamStatLine(), new TeamStatLine(),
            [new PlayerStatLine { PlayerId = striker.Id, TeamId = world.Mine.Id, Minutes = 90, Started = true, Goals = 3, Rating = 9.0 }],
            striker.Id));
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        var item = Assert.Single(await world.FeedAsync(), n => n.Kind == NewsKind.MidSeason);
        Assert.Equal("Mövsümün yarısı: Mine 1. yerdə", item.Headline);
        Assert.StartsWith(
            "Premier League: 2 klub arasında 1. yer, 7 xal. 2 qələbə, 1 heç-heçə, 0 məğlubiyyət; qollar 6–2. Cədvəlin başındasınız.",
            item.Body);
        Assert.Contains($"Bombardir: {striker.Name}, 3 qol.", item.Body);
        // One match is too few to be the best man of a half.
        Assert.DoesNotContain("Ən yaxşı oyunçu", item.Body);
        Assert.EndsWith("İdarə heyətinin hədəfi 10. yer: yoldasınız.", item.Body);
        Assert.Equal(world.Mine.Id, item.TeamId);
    }

    [Fact]
    public async Task OnlyTheRoundThatHalvesTheLeagueBringsIt()
    {
        using var world = new World(week: 2, teamCount: 4);
        world.Play(world.Mine, world.Rival, 2, 0, week: 1);
        world.Play(world.Rival, world.Mine, 1, 1, week: 2);

        await world.WriteAsync();
        Assert.DoesNotContain(await world.FeedAsync(), n => n.Kind == NewsKind.MidSeason);

        world.Play(world.Mine, world.Rival, 3, 1, week: 3);
        world.Play(world.Rival, world.Mine, 0, 0, week: 4);
        world.Season.CurrentWeek = 4;
        await world.WriteAsync();
        Assert.DoesNotContain(await world.FeedAsync(), n => n.Kind == NewsKind.MidSeason);
    }

    [Fact]
    public void BehindTheLeaderAndTheGoalTheItemSaysByHowMuch()
    {
        var leader = new StandingsRow(1, Guid.NewGuid(), "Liverpool", 19, 15, 3, 1, 40, 12);
        var row = new StandingsRow(7, Guid.NewGuid(), "Arsenal", 19, 9, 5, 5, 30, 22);
        var rice = new YearStarDto(Guid.NewGuid(), "Declan Rice", 17, 7.314, 3, 4);
        var saka = new YearStarDto(Guid.NewGuid(), "Bukayo Saka", 18, 7.1, 9, 6);

        var (headline, body) = MidSeason.Write("Premier League", row, leader, 20, 4, rice, saka);

        Assert.Equal("Mövsümün yarısı: Arsenal 7. yerdə", headline);
        Assert.Equal(
            "Premier League: 20 klub arasında 7. yer, 32 xal. 9 qələbə, 5 heç-heçə, 5 məğlubiyyət; qollar 30–22. " +
            "Lider Liverpool, 48 xal: 16 xal öndədir. Bombardir: Bukayo Saka, 9 qol. " +
            "Ən yaxşı oyunçu: Declan Rice, 17 matçda orta reytinq 7.31. İdarə heyətinin hədəfi 4. yer: 3 pillə geridəsiniz.",
            body);
    }

    /// <summary>A match's stat lines: every listed player ninety minutes at the given rating.</summary>
    private static string Lines(params (Player Player, Guid TeamId, double Rating, int Goals)[] lines) =>
        MatchStatisticsStore.Write(new MatchStatistics(new TeamStatLine(), new TeamStatLine(),
            lines.Select(l => new PlayerStatLine
            {
                PlayerId = l.Player.Id, TeamId = l.TeamId, Minutes = 90, Started = true, Rating = l.Rating, Goals = l.Goals
            }).ToList(),
            null));

    [Fact]
    public async Task TheMonthsBestPlayerIsNewsAndOneOfOursIsTheHappierForIt()
    {
        using var world = new World(week: 4);
        var striker = world.Mine.Players.First(p => p.IsStarter && p.Position == Position.FWD);
        var keeper = world.Rival.Players.First(p => p.IsStarter && p.Position == Position.GK);
        var morale = striker.Morale;
        world.Play(world.Mine, world.Rival, 2, 0, week: 3).StatisticsJson =
            Lines((striker, world.Mine.Id, 8.4, 2), (keeper, world.Rival.Id, 6.1, 0));
        world.Play(world.Rival, world.Mine, 0, 1, week: 4).StatisticsJson =
            Lines((striker, world.Mine.Id, 7.6, 1), (keeper, world.Rival.Id, 7.0, 0));
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        var item = Assert.Single(await world.FeedAsync(), n => n.Kind == NewsKind.PlayerOfTheMonth);
        Assert.Equal("Ayın oyunçusu: Premier League, 1. ay", item.Headline);
        Assert.Equal($"{striker.Name} (Mine): 2 matçda orta reytinq 8.00, 3 qol, 0 ötürmə. Sizin oyunçunuzdur; əhvalı yüksəldi.",
            item.Body);
        Assert.Equal(world.Mine.Id, item.TeamId);
        Assert.Equal(morale + PlayerOfTheMonth.MoraleLift, (await world.Db.Players.FindAsync(striker.Id))!.Morale);
    }

    [Fact]
    public async Task TheAwardComesOnlyAtTheEndOfAMonth()
    {
        using var world = new World(week: 5);
        var striker = world.Mine.Players.First(p => p.IsStarter && p.Position == Position.FWD);
        world.Play(world.Mine, world.Rival, 2, 0, week: 4).StatisticsJson = Lines((striker, world.Mine.Id, 8.4, 2));
        world.Play(world.Rival, world.Mine, 0, 1, week: 5).StatisticsJson = Lines((striker, world.Mine.Id, 7.6, 1));
        await world.Db.SaveChangesAsync();

        await world.WriteAsync();

        Assert.DoesNotContain(await world.FeedAsync(), n => n.Kind == NewsKind.PlayerOfTheMonth);
    }

    [Fact]
    public void ACameoInOneRoundOfThreeIsNotEnough()
    {
        var club = Guid.NewGuid();
        var regular = new Player { Id = Guid.NewGuid(), Name = "Regular" };
        var cameo = new Player { Id = Guid.NewGuid(), Name = "Cameo" };
        Match Round(int week, params (Player, Guid, double, int)[] lines) =>
            new() { Id = Guid.NewGuid(), WeekNumber = week, IsPlayed = true, StatisticsJson = Lines(lines) };

        var winner = PlayerOfTheMonth.Pick([
            Round(1, (regular, club, 7.0, 0), (cameo, club, 9.5, 2)),
            Round(2, (regular, club, 7.2, 1)),
            Round(3, (regular, club, 6.9, 0))
        ]);

        Assert.NotNull(winner);
        Assert.Equal(regular.Id, winner.PlayerId);
        Assert.Equal(3, winner.Appearances);
    }

    [Fact]
    public async Task ASaveKeepsOnlyItsNewestItems()
    {
        using var world = new World(week: 3);
        var start = DateTime.UtcNow.AddDays(-1);
        world.Db.NewsItems.AddRange(Enumerable.Range(0, Newsroom.MaxItemsPerSave).Select(i => new NewsItem
        {
            Id = Guid.NewGuid(), SeasonId = world.Season.Id, Year = 1, Week = 1,
            Kind = NewsKind.Window, Headline = $"old {i}", CreatedAt = start.AddSeconds(i)
        }));
        await world.Db.SaveChangesAsync();

        var before = Newsroom.Take(world.Season);
        world.Season.BoardConfidence = 80;
        await world.WriteAsync(before);

        var feed = await world.FeedAsync();
        Assert.Equal(Newsroom.MaxItemsPerSave, feed.Count);
        Assert.DoesNotContain(feed, n => n.Headline == "old 0");
        Assert.Contains(feed, n => n.Headline == "İdarə heyəti işinizdən razıdır");
    }

    [Theory]
    [InlineData(55_000_000, "€55M")]
    [InlineData(27_700_000, "€27.7M")]
    [InlineData(750_000, "€750K")]
    [InlineData(900, "€900")]
    public void FeesReadAsTheFrontendPrintsThem(decimal amount, string expected) =>
        Assert.Equal(expected, Newsroom.Money(amount));

    [Fact]
    public async Task AFirstWinIsNewsOnceAndNeverAgain()
    {
        using var world = new World(week: 1);
        world.Season.AchievementsJson = "[]";
        world.Play(world.Mine, world.Rival, 2, 0, week: 1);

        await world.WriteAsync();
        world.Season.CurrentWeek = 2;
        world.Play(world.Rival, world.Mine, 0, 1, week: 2);
        await world.WriteAsync();

        var news = (await world.FeedAsync()).Where(n => n.Kind == NewsKind.Achievement).ToList();
        Assert.Equal("Yeni nailiyyət: İlk qələbə", Assert.Single(news).Headline);
        Assert.Equal(world.Mine.Id, news[0].TeamId);
        Assert.Contains(Achievements.Read(world.Season), e => e.Kind == AchievementKind.FirstWin && e.Year == 1 && e.Week == 1);
    }

    [Fact]
    public async Task ASaveFromBeforeAchievementsGetsThemQuietly()
    {
        using var world = new World(week: 1);
        world.Play(world.Mine, world.Rival, 2, 0, week: 1);

        await world.WriteAsync();

        Assert.DoesNotContain(await world.FeedAsync(), n => n.Kind == NewsKind.Achievement);
        Assert.Contains(Achievements.Read(world.Season), e => e.Kind == AchievementKind.FirstWin);
    }
}

public class NewsServiceTests
{
    [Fact]
    public async Task TheFeedIsNewestFirstAndOpeningItMarksItRead()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow };
        db.Seasons.Add(season);
        var now = DateTime.UtcNow;
        db.NewsItems.AddRange(
            new NewsItem { Id = Guid.NewGuid(), SeasonId = season.Id, Year = 1, Week = 2, Headline = "week 2", CreatedAt = now },
            new NewsItem { Id = Guid.NewGuid(), SeasonId = season.Id, Year = 2, Week = 0, Headline = "summer", CreatedAt = now },
            new NewsItem { Id = Guid.NewGuid(), SeasonId = season.Id, Year = 1, Week = 7, Headline = "week 7", CreatedAt = now, IsRead = true });
        await db.SaveChangesAsync();

        var service = new NewsService(db);
        var feed = await service.GetAsync("u", season.Id, 50);

        Assert.Equal(2, feed.Unread);
        Assert.Equal(["summer", "week 7", "week 2"], feed.Items.Select(i => i.Headline));

        await service.MarkReadAsync("u", season.Id);
        Assert.Equal(0, (await service.GetAsync("u", season.Id, 50)).Unread);
    }

    [Fact]
    public async Task AnotherManagersFeedIsNotTheirsToRead()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow };
        db.Seasons.Add(season);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => new NewsService(db).GetAsync("someone else", season.Id, 50));
    }
}

public class BoardTrophyTests
{
    [Fact]
    public async Task ACupWonThisWeekIsCountedAndOneFromEarlierIsNot()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow };
        var mine = TestTeamFactory.CreateWithBench("Mine", 75);
        var rival = TestTeamFactory.CreateWithBench("Rival", 74);
        mine.SeasonId = rival.SeasonId = season.Id;

        Competition Cup(CompetitionKind kind, Guid? winner, int finalWeek, out Match final)
        {
            var cup = new Competition
            {
                Id = Guid.NewGuid(), SeasonId = season.Id, Name = kind.ToString(), Kind = kind, WinnerTeamId = winner
            };
            final = new Match
            {
                Id = Guid.NewGuid(), CompetitionId = cup.Id, WeekNumber = finalWeek,
                HomeTeamId = mine.Id, AwayTeamId = rival.Id, IsPlayed = true
            };
            return cup;
        }

        var europa = Cup(CompetitionKind.EuropaLeague, mine.Id, 38, out var europaFinal);
        var domestic = Cup(CompetitionKind.DomesticCup, mine.Id, 37, out var domesticFinal);
        var lost = Cup(CompetitionKind.ConferenceLeague, rival.Id, 38, out var lostFinal);

        db.Seasons.Add(season);
        db.Teams.AddRange(mine, rival);
        db.Competitions.AddRange(europa, domestic, lost);
        db.Matches.AddRange(europaFinal, domesticFinal, lostFinal);
        await db.SaveChangesAsync();

        var won = await Careers.Board.TrophiesWonAsync(db, season.Id, mine.Id, 38);

        Assert.Equal([CompetitionKind.EuropaLeague], won);
        Assert.Equal(25, won.Sum(Careers.Board.TrophyBonus));
    }
}

public class NewsOrderTests
{
    [Fact]
    public async Task TheSummersItemsKeepTheirOrderAtTheDatabasesPrecision()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow, Year = 2 };
        db.Seasons.Add(season);
        await db.SaveChangesAsync();
        var clubId = Guid.NewGuid();

        var verdict = new Careers.SeasonRollover.BoardVerdict(
            BoardGoal.TopHalf, 10, 4, true, 80, false, "Mine", BoardGoal.TopFour, 4);
        await new Newsroom(db, new StandingsCalculator()).WriteSummerAsync(
            season, clubId, "Mine", verdict,
            [new Careers.SeasonRollover.ReleasedPlayer("Old Boy", 33, 70, "Elsewhere")], []);

        // PostgreSQL keeps microseconds: items must still sort apart there.
        var items = await db.NewsItems.ToListAsync();
        var order = items
            .OrderBy(n => n.CreatedAt.Ticks / 10)
            .Select(n => n.Kind)
            .ToList();

        Assert.Equal(items.Count, items.Select(n => n.CreatedAt.Ticks / 10).Distinct().Count());
        Assert.Equal([NewsKind.SeasonReview, NewsKind.Board, NewsKind.Departure], order);
    }
}

public class SummerRestTests
{
    [Fact]
    public async Task TheSummerRestsEveryoneButABanStands()
    {
        using var world = new CareerWorld();
        var player = world.Clubs[0].Players.First(p => p.IsStarter && p.Position == Position.DEF);
        player.Condition = 40;
        player.YellowCards = 4;
        player.MatchesInjured = 3;
        player.MatchesSuspended = 2;
        await world.Db.SaveChangesAsync();

        await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);

        var after = await world.Db.Players.SingleAsync(p => p.Id == player.Id);
        Assert.Equal(100, after.Condition);
        Assert.Equal(0, after.YellowCards);
        Assert.Equal(0, after.MatchesInjured);
        Assert.Equal(2, after.MatchesSuspended);
    }

}
