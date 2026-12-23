using TactIQ.Application.Careers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using static TactIQ.Application.Careers.Achievements;

namespace TactIQ.Application.Tests;

/// <summary>The manager's milestones, read from what his career already holds.</summary>
public class AchievementsTests
{
    private static Facts Career(int played = 0, int won = 0, int clubs = 1, bool promoted = false,
        params (CompetitionKind, int)[] trophies) => new(played, won, clubs, trophies, promoted);

    [Fact]
    public void MatchesAndWinsAreCountedAcrossTheWholeCareer()
    {
        Assert.Empty(Of(Career()));
        Assert.Equal([AchievementKind.FirstWin], Of(Career(played: 3, won: 1)));
        Assert.Equal(
            [AchievementKind.FirstWin, AchievementKind.Matches50, AchievementKind.Matches100, AchievementKind.Wins100],
            Of(Career(played: 180, won: 100)));
    }

    [Fact]
    public void EachTrophyIsItsOwnAchievement()
    {
        var earned = Of(Career(played: 40, won: 25, trophies:
            [(CompetitionKind.League, 1), (CompetitionKind.ChampionsLeague, 2), (CompetitionKind.ConferenceLeague, 3)]));

        Assert.Contains(AchievementKind.LeagueTitle, earned);
        Assert.Contains(AchievementKind.ChampionsLeague, earned);
        Assert.Contains(AchievementKind.ConferenceLeague, earned);
        Assert.DoesNotContain(AchievementKind.EuropaLeague, earned);
        Assert.DoesNotContain(AchievementKind.DomesticCup, earned);
    }

    [Fact]
    public void ADoubleIsTheLeagueAndTheCupInOneYear()
    {
        Assert.DoesNotContain(AchievementKind.Double,
            Of(Career(trophies: [(CompetitionKind.League, 1), (CompetitionKind.DomesticCup, 2)])));
        Assert.Contains(AchievementKind.Double,
            Of(Career(trophies: [(CompetitionKind.League, 2), (CompetitionKind.DomesticCup, 2)])));
    }

    [Fact]
    public void ThreeClubsAndAPromotion()
    {
        var earned = Of(Career(clubs: 3, promoted: true));

        Assert.Contains(AchievementKind.ThreeClubs, earned);
        Assert.Contains(AchievementKind.Promotion, earned);
        Assert.DoesNotContain(AchievementKind.ThreeClubs, Of(Career(clubs: 2)));
    }

    [Fact]
    public void EveryAchievementHasATitleAndADescription() =>
        Assert.All(All, kind =>
        {
            Assert.False(string.IsNullOrWhiteSpace(Title(kind)));
            Assert.NotEqual(kind.ToString(), Title(kind));
            Assert.False(string.IsNullOrWhiteSpace(Description(kind)));
        });

    [Fact]
    public async Task ATrophyCountsOnlyForTheClubHeHadThatYear()
    {
        using var db = TestDbContext.Create();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var season = new Season { Id = Guid.NewGuid(), UserId = "u", Name = "s", CreatedAt = DateTime.UtcNow, Year = 3 };
        ManagerCareer.Write(season,
        [
            new ManagerCareer.Spell { TeamId = first, TeamName = "First", FromYear = 1, FromWeek = 1, ToYear = 1, ToWeek = 20 },
            new ManagerCareer.Spell { TeamId = second, TeamName = "Second", FromYear = 2, FromWeek = 0 }
        ]);
        db.Seasons.Add(season);
        db.SeasonRecords.AddRange(
            // His first club won the league after he had gone.
            Record(season, 1, CompetitionKind.League, first),
            Record(season, 2, CompetitionKind.DomesticCup, second));
        await db.SaveChangesAsync();

        var facts = await FactsAsync(db, season, default);

        Assert.Equal([(CompetitionKind.DomesticCup, 2)], facts.Trophies);
        Assert.Equal(2, facts.Clubs);
    }

    private static SeasonRecord Record(Season season, int year, CompetitionKind kind, Guid champion) => new()
    {
        Id = Guid.NewGuid(), SeasonId = season.Id, Year = year, Kind = kind, CompetitionName = kind.ToString(),
        ChampionTeamId = champion, ChampionTeamName = "x", RecordedAt = DateTime.UtcNow
    };
}
