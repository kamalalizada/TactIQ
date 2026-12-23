using TactIQ.Application.Careers;
using TactIQ.Application.Matches;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// A player's past seasons are kept at the rollover, one line per club, and
/// shown on his page after the matches they came from are gone.
/// </summary>
public class PlayerHistoryTests
{
    [Fact]
    public async Task AYearIsKeptPerClubAndShownOnHisPageAfterwards()
    {
        using var db = TestDbContext.Create();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow, Year = 3 };
        var old = TestTeamFactory.CreateWithBench("Old", 75);
        var now = TestTeamFactory.CreateWithBench("Now", 75);
        old.SeasonId = now.SeasonId = season.Id;

        var keeper = now.Players.First(p => p.Position == Position.GK);
        var striker = now.Players.First(p => p.Position == Position.FWD);
        var gone = Guid.NewGuid(); // retired or never in the save

        Match Played(Team home, Team away, int hg, int ag, params PlayerStatLine[] lines) => new()
        {
            Id = Guid.NewGuid(), HomeTeamId = home.Id, AwayTeamId = away.Id, HomeGoals = hg, AwayGoals = ag, IsPlayed = true,
            StatisticsJson = MatchStatisticsStore.Write(new MatchStatistics(
                new TeamStatLine { TeamId = home.Id }, new TeamStatLine { TeamId = away.Id }, lines, null)),
        };

        var matches = new[]
        {
            // Autumn: the striker plays for Old.
            Played(old, now, 2, 0,
                new PlayerStatLine { PlayerId = striker.Id, TeamId = old.Id, Minutes = 90, Started = true, Goals = 2, Rating = 8.0 },
                new PlayerStatLine { PlayerId = keeper.Id, TeamId = now.Id, Minutes = 90, Started = true, Rating = 6.0 },
                new PlayerStatLine { PlayerId = gone, TeamId = now.Id, Minutes = 90, Started = true, Rating = 6.0 }),
            // Spring: both at Now, a clean sheet for the keeper.
            Played(now, old, 1, 0,
                new PlayerStatLine { PlayerId = striker.Id, TeamId = now.Id, Minutes = 30, Assists = 1, Rating = 7.0 },
                new PlayerStatLine { PlayerId = keeper.Id, TeamId = now.Id, Minutes = 90, Started = true, Rating = 7.0 }),
            // Not played: counts for nothing.
            new Match { Id = Guid.NewGuid(), HomeTeamId = now.Id, AwayTeamId = old.Id, IsPlayed = false },
        };

        var lines = PlayerHistory.Lines(season, matches, [old, now]);

        Assert.DoesNotContain(lines, l => l.PlayerId == gone);
        var strikerLines = lines.Where(l => l.PlayerId == striker.Id).OrderBy(l => l.TeamName).ToList();
        Assert.Equal(["Now", "Old"], strikerLines.Select(l => l.TeamName));
        Assert.Equal((1, 0, 1, 30), (strikerLines[0].Appearances, strikerLines[0].Starts, strikerLines[0].Assists, strikerLines[0].Minutes));
        Assert.Equal((1, 2, 8.0), (strikerLines[1].Appearances, strikerLines[1].Goals, strikerLines[1].AverageRating!.Value));
        Assert.All(lines, l => Assert.Equal(3, l.Year));

        var keeperLine = Assert.Single(lines, l => l.PlayerId == keeper.Id);
        Assert.Equal(2, keeperLine.Appearances);
        Assert.Equal(1, keeperLine.CleanSheets);
        Assert.Equal(6.5, keeperLine.AverageRating);

        // On his page the next year, with this year's matches gone.
        db.Seasons.Add(season);
        db.Teams.AddRange(old, now);
        db.PlayerSeasonLines.AddRange(lines);
        await db.SaveChangesAsync();
        season.Year = 4;
        await db.SaveChangesAsync();

        var page = await new PlayerSeasonService(db).GetAsync("u", season.Id, striker.Id, default);

        Assert.Empty(page.Matches);
        Assert.Equal(2, page.History.Count);
        Assert.Equal(3, page.History[0].Year);
        Assert.Equal("Old", page.History[0].TeamName); // more minutes first within a year
    }
}
