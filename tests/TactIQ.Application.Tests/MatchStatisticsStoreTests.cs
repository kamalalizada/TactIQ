using TactIQ.Application.Simulation;
using TactIQ.Application.Statistics;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Tests;

public class MatchStatisticsStoreTests
{
    private static (Team Home, Team Away, Match Match) Played(int seed)
    {
        var home = TestTeamFactory.CreateWithBench("Home", 78);
        var away = TestTeamFactory.CreateWithBench("Away", 72);
        var result = new MatchEngine(new Random(seed)).SimulateInstant(home, away);

        var match = new Match
        {
            Id = Guid.NewGuid(),
            HomeTeamId = home.Id,
            HomeTeam = home,
            AwayTeamId = away.Id,
            AwayTeam = away,
            WeekNumber = seed,
            HomeGoals = result.HomeGoals,
            AwayGoals = result.AwayGoals,
            IsPlayed = true,
            StatisticsJson = MatchStatisticsStore.Write(result.Statistics)
        };

        foreach (var e in result.Events)
            match.Events.Add(new MatchEvent
            {
                Minute = e.Minute, EventType = e.EventType, TeamId = e.TeamId,
                PlayerId = e.PlayerId, AssistPlayerId = e.AssistPlayerId, Description = e.Description
            });

        return (home, away, match);
    }

    [Fact]
    public void StatisticsSurviveTheTripThroughTheDatabaseColumn()
    {
        var home = TestTeamFactory.CreateWithBench("Home", 78);
        var away = TestTeamFactory.CreateWithBench("Away", 72);
        var original = new MatchEngine(new Random(5)).SimulateInstant(home, away).Statistics!;

        var read = MatchStatisticsStore.Read(MatchStatisticsStore.Write(original))!;

        Assert.Equal(original.Home.Shots, read.Home.Shots);
        Assert.Equal(original.Away.Possession, read.Away.Possession);
        Assert.Equal(original.Home.Xg, read.Home.Xg);
        Assert.Equal(original.Home.AttacksByLane, read.Home.AttacksByLane);
        Assert.Equal(original.PlayerOfTheMatchId, read.PlayerOfTheMatchId);
        Assert.Equal(original.Players.Count, read.Players.Count);
        Assert.Equal(original.Players.Select(p => p.Rating), read.Players.Select(p => p.Rating));
    }

    [Fact]
    public void AMatchFromBeforeStatisticsReadsAsNone()
    {
        Assert.Null(MatchStatisticsStore.Read(null));
        Assert.Null(MatchStatisticsStore.Read(""));
        Assert.Null(MatchStatisticsStore.Read("{not json"));
    }

    [Fact]
    public void TheSeasonChartsUseWhoWasReallyOnThePitch()
    {
        var games = Enumerable.Range(1, 6).Select(Played).ToList();

        // The same two clubs each time, so a season of six meetings.
        var home = games[0].Home;
        var away = games[0].Away;
        var matches = games.Select(g =>
        {
            g.Match.HomeTeamId = home.Id;
            g.Match.AwayTeamId = away.Id;
            return g.Match;
        }).ToList();

        // Re-point each match's statistics at the first pair's players, slot for slot.
        for (var i = 0; i < games.Count; i++)
        {
            var stats = MatchStatisticsStore.Read(matches[i].StatisticsJson)!;
            var map = games[i].Home.Players.Zip(home.Players).Concat(games[i].Away.Players.Zip(away.Players))
                .ToDictionary(x => x.First.Id, x => x.Second.Id);
            foreach (var line in stats.Players)
            {
                line.PlayerId = map[line.PlayerId];
                line.TeamId = line.TeamId == games[i].Home.Id ? home.Id : away.Id;
            }
            stats.Home.TeamId = home.Id;
            stats.Away.TeamId = away.Id;
            matches[i].StatisticsJson = MatchStatisticsStore.Write(stats);
            matches[i].Events.Clear();
        }

        var result = new StatisticsCalculator().Calculate([home, away], matches);

        // Every starter of either side played all six, events or not.
        Assert.NotEmpty(result.TopRated);
        Assert.All(result.TopRated, r => Assert.InRange(r.AverageRating!.Value, 3.0, 10.0));
        Assert.Contains(result.TopRated.Concat(result.TopScorers), r => r.MatchesPlayed == 6);

        Assert.Equal(2, result.TeamXg.Count);
        Assert.All(result.TeamXg, r => Assert.Equal(6, r.Matches));
        Assert.True(result.TeamXg.Sum(r => r.Xg) > 0);
    }
}
