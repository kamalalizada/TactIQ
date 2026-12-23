using TactIQ.Application.Matches;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// A player's season page: every match he played, for whichever club, and
/// the totals that follow from them.
/// </summary>
public class PlayerSeasonTests
{
    [Fact]
    public async Task ASigningKeepsTheMatchesHePlayedForHisOldClub()
    {
        using var db = TestDbContext.Create();
        var season = new Season
        {
            Id = Guid.NewGuid(), UserId = "u", Name = "s", GameMode = GameMode.ManagerMode,
            CreatedAt = DateTime.UtcNow, CurrentWeek = 30, Year = 1
        };
        var old = TestTeamFactory.CreateWithBench("Old", 75);
        var now = TestTeamFactory.CreateWithBench("Now", 75);
        var other = TestTeamFactory.CreateWithBench("Other", 75);
        old.SeasonId = now.SeasonId = other.SeasonId = season.Id;
        var league = new Competition
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, Name = "Liqa", Kind = CompetitionKind.League,
            Country = "England", Division = 1, TeamCount = 3
        };

        // He moved from Old to Now in January.
        var player = old.Players.First(p => p.Position == Position.FWD);
        old.Players.Remove(player);
        now.Players.Add(player);
        player.TeamId = now.Id;

        Match Played(int week, Team home, Team away, int hg, int ag, PlayerStatLine? line, bool potm = false) => new()
        {
            Id = Guid.NewGuid(), CompetitionId = league.Id, WeekNumber = week, Day = 6,
            HomeTeamId = home.Id, AwayTeamId = away.Id, HomeGoals = hg, AwayGoals = ag, IsPlayed = true,
            StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(
                new TeamStatLine { TeamId = home.Id }, new TeamStatLine { TeamId = away.Id },
                line is null ? [] : [line], potm ? player.Id : null)),
        };

        var autumn = Played(5, old, other, 2, 1,
            new PlayerStatLine { PlayerId = player.Id, TeamId = old.Id, Minutes = 90, Started = true, Goals = 2, Rating = 8.4 },
            potm: true);
        var spring = Played(25, other, now, 0, 0,
            new PlayerStatLine { PlayerId = player.Id, TeamId = now.Id, Minutes = 20, Assists = 1, YellowCards = 1, Rating = 6.6 });
        var benched = Played(26, now, other, 1, 0, null);
        var oldAfter = Played(27, old, other, 3, 3, null);

        db.Seasons.Add(season);
        db.Teams.AddRange(old, now, other);
        db.Competitions.Add(league);
        db.Matches.AddRange(autumn, spring, benched, oldAfter);
        db.Transfers.Add(new Transfer
        {
            Id = Guid.NewGuid(), SeasonId = season.Id, PlayerId = player.Id, PlayerName = player.Name,
            FromTeamId = old.Id, FromTeamName = old.Name, ToTeamId = now.Id, ToTeamName = now.Name,
            Amount = 10_000_000m, Week = 20, Year = 1, CompletedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var page = await new PlayerSeasonService(db).GetAsync("u", season.Id, player.Id, default);

        Assert.Equal("Now", page.TeamName);
        Assert.Equal([autumn.Id, spring.Id], page.Matches.Select(m => m.MatchId));

        var first = page.Matches[0];
        Assert.Equal("Old", first.TeamName);
        Assert.Equal("Other", first.Opponent);
        Assert.True(first.AtHome);
        Assert.Equal((2, 1), (first.GoalsFor, first.GoalsAgainst));
        Assert.True(first.PlayerOfTheMatch);

        var second = page.Matches[1];
        Assert.False(second.AtHome);
        Assert.False(second.Started);

        var totals = page.Totals;
        Assert.Equal(2, totals.Appearances);
        Assert.Equal(1, totals.Starts);
        Assert.Equal(110, totals.Minutes);
        Assert.Equal(2, totals.Goals);
        Assert.Equal(1, totals.Assists);
        Assert.Equal(7.5, totals.AverageRating);
        Assert.Equal(1, totals.YellowCards);
        Assert.Equal(1, totals.PlayerOfTheMatch);
        Assert.Equal(0, totals.CleanSheets);
    }

    [Fact]
    public void AKeeperOnThePitchLongEnoughInACleanGameKeepsAShutOut()
    {
        PlayerSeasonMatchDto Row(int minutes, int against) => new(
            Guid.NewGuid(), 1, "Liqa", Guid.Empty, "A", "B", true, 1, against,
            minutes >= 60, minutes, 0, 0, 0, 0, 7.0, 0, 0, false);

        var rows = new[] { Row(90, 0), Row(45, 0), Row(90, 2), Row(PlayerSeasonService.CleanSheetMinutes, 0) };

        Assert.Equal(2, PlayerSeasonService.Totals(rows, Position.GK).CleanSheets);
        Assert.Equal(0, PlayerSeasonService.Totals(rows, Position.FWD).CleanSheets);
    }

    [Fact]
    public async Task AnotherManagersSeasonIsNotFound()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "someone", Name = "s", CreatedAt = DateTime.UtcNow };
        db.Seasons.Add(season);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => new PlayerSeasonService(db).GetAsync("u", season.Id, Guid.NewGuid(), default));
    }
}
