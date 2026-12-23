using TactIQ.Application.Careers;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Tests;

/// <summary>
/// The manager's year at a glance, shown as the next begins: the record, the
/// best win and the worst defeat, the player of the year and the top scorer,
/// and the milestones reached.
/// </summary>
public class YearReviewTests
{
    private static readonly Guid Club = Guid.NewGuid();

    [Fact]
    public void TheRecordCountsEveryMatchFromTheClubsSide()
    {
        var results = YearReview.Summarise(
        [
            Played(home: true, 3, 1, week: 1),
            Played(home: false, 1, 1, week: 2),
            Played(home: false, 0, 2, week: 3),
            Played(home: true, 4, 0, week: 4),
        ], Club);

        Assert.Equal(4, results.Played);
        Assert.Equal((2, 1, 1), (results.Won, results.Drawn, results.Lost));
        // Away from home the club's goals are the away side's.
        Assert.Equal((1 + 0 + 3 + 4, 1 + 2 + 1 + 0), (results.GoalsFor, results.GoalsAgainst));
    }

    [Fact]
    public void TheBestWinIsTheWidestMarginAndTheWorstDefeatTheHeaviest()
    {
        var results = YearReview.Summarise(
        [
            Played(home: true, 3, 1, week: 1),
            Played(home: true, 4, 0, week: 2),
            Played(home: false, 0, 5, week: 3),
            Played(home: true, 0, 3, week: 4),
            Played(home: false, 1, 0, week: 5),
        ], Club);

        Assert.Equal((4, 0, 2), (results.BestWin!.GoalsFor, results.BestWin.GoalsAgainst, results.BestWin.Week));
        Assert.Equal((0, 5, 3), (results.WorstDefeat!.GoalsFor, results.WorstDefeat.GoalsAgainst, results.WorstDefeat.Week));
        Assert.Equal("Rəqib 3", results.WorstDefeat.OpponentName);
    }

    [Fact]
    public void BetweenEqualWinsAnAwayWinIsTheBetterOne()
    {
        var results = YearReview.Summarise(
        [
            Played(home: true, 2, 0, week: 1),
            Played(home: false, 2, 0, week: 2),
        ], Club);

        Assert.False(results.BestWin!.Home);
    }

    [Fact]
    public void AYearWithoutAWinOrADefeatHasNeither()
    {
        var results = YearReview.Summarise([Played(home: true, 1, 1, week: 1)], Club);

        Assert.Null(results.BestWin);
        Assert.Null(results.WorstDefeat);
    }

    [Fact]
    public void ThePlayerOfTheYearMustBeARegular()
    {
        var star = Line("Star", apps: 4, rating: 8.9, goals: 1);
        var regular = Line("Regular", apps: 30, rating: 7.4, goals: 2);
        var scorer = Line("Scorer", apps: 25, rating: 7.1, goals: 18);
        var names = new[] { star, regular, scorer }.ToDictionary(l => l.PlayerId, l => l.TeamName);

        var (player, top) = YearReview.Stars([star, regular, scorer], names, clubMatches: 46);

        // 40% of 46 matches is 19: four games are not a year.
        Assert.Equal("Regular", player!.Name);
        Assert.Equal(7.4, player.AverageRating);
        Assert.Equal("Scorer", top!.Name);
        Assert.Equal(18, top.Goals);
    }

    [Fact]
    public void AShortYearStillAsksForFiveAppearances()
    {
        var four = Line("Four", apps: 4, rating: 8.0, goals: 0);
        var names = new Dictionary<Guid, string> { [four.PlayerId] = "Four" };

        var (player, top) = YearReview.Stars([four], names, clubMatches: 6);

        Assert.Null(player);
        Assert.Null(top);
    }

    [Fact]
    public void TheYearsMilestonesIncludeThoseItsClosingAwarded()
    {
        var season = new Season { Year = 3 };
        Achievements.Write(season,
        [
            new Achievements.Earned(AchievementKind.FirstWin, 1, 2),
            new Achievements.Earned(AchievementKind.LeagueTitle, 2, 46),
            new Achievements.Earned(AchievementKind.Promotion, 3, 0),
        ]);

        var earned = YearReview.Earned(season, closedYear: 2);

        Assert.Equal(["LeagueTitle", "Promotion"], earned.Select(a => a.Kind));
    }

    [Fact]
    public async Task TheRolloverCarriesTheReviewOfTheManagersYear()
    {
        using var world = new CareerWorld();

        var rollover = await world.Service.AdvanceAsync(CareerWorld.UserId, world.Season.Id);

        var review = Assert.IsType<YearReviewDto>(rollover.Review);
        Assert.Equal("Klub 0", review.ClubName);
        // Four clubs, each met home and away; the strongest wins every one 2–0.
        Assert.Equal((6, 6, 0, 0), (review.Played, review.Won, review.Drawn, review.Lost));
        Assert.Equal((12, 0), (review.GoalsFor, review.GoalsAgainst));
        Assert.False(review.BestWin!.Home);
        Assert.Null(review.WorstDefeat);
    }

    private static Match Played(bool home, int clubGoals, int theirGoals, int week)
    {
        var club = new Team { Id = Club, Name = "Biz" };
        var other = new Team { Id = Guid.NewGuid(), Name = $"Rəqib {week}" };
        return new Match
        {
            Id = Guid.NewGuid(),
            WeekNumber = week,
            Competition = new Competition { Name = "Liqa" },
            HomeTeamId = home ? club.Id : other.Id,
            AwayTeamId = home ? other.Id : club.Id,
            HomeTeam = home ? club : other,
            AwayTeam = home ? other : club,
            HomeGoals = home ? clubGoals : theirGoals,
            AwayGoals = home ? theirGoals : clubGoals,
            IsPlayed = true
        };
    }

    /// <summary>A season line; the name rides in TeamName for the test's name map.</summary>
    private static PlayerSeasonLine Line(string name, int apps, double rating, int goals) => new()
    {
        Id = Guid.NewGuid(),
        PlayerId = Guid.NewGuid(),
        TeamName = name,
        Appearances = apps,
        AverageRating = rating,
        Goals = goals
    };
}
