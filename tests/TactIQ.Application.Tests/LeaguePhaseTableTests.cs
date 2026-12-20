using TactIQ.Application.Europe;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class LeaguePhaseTableTests
{
    private static Match Played(Guid home, Guid away, int homeGoals, int awayGoals) => new()
    {
        HomeTeamId = home,
        AwayTeamId = away,
        HomeGoals = homeGoals,
        AwayGoals = awayGoals,
        IsPlayed = true,
        Round = CupRound.LeaguePhase
    };

    [Fact]
    public void ClubsAreRankedByPointsThenGoalDifferenceThenGoalsThenWinsThenStrength()
    {
        var a = Guid.NewGuid(); // 6 pts
        var b = Guid.NewGuid(); // 3 pts, +3
        var c = Guid.NewGuid(); // 3 pts, +1, 4 scored
        var d = Guid.NewGuid(); // 3 pts, +1, 2 scored, 1 win
        var e = Guid.NewGuid(); // 3 pts, +1, 2 scored, 1 win, weaker than d
        var f = Guid.NewGuid();

        var matches = new[]
        {
            Played(a, f, 1, 0),
            Played(a, f, 1, 0),
            Played(b, f, 3, 0),
            Played(c, f, 4, 3),
            Played(d, f, 2, 1),
            Played(e, f, 2, 1),
        };

        var strength = new Dictionary<Guid, double> { [a] = 70, [b] = 70, [c] = 70, [d] = 80, [e] = 75, [f] = 60 };

        var table = LeaguePhaseTable.Build([a, b, c, d, e, f], matches, strength);

        Assert.Equal([a, b, c, d, e, f], table.Select(r => r.TeamId));
        Assert.Equal(Enumerable.Range(1, 6), table.Select(r => r.Rank));
        Assert.Equal(6, table[0].Points);
        Assert.Equal(2, table[0].Played);
        Assert.Equal(-8, table[5].GoalDifference);
    }

    [Fact]
    public void AWinCountsForMoreThanThreeDraws()
    {
        var winner = Guid.NewGuid();
        var drawer = Guid.NewGuid();
        var x = Guid.NewGuid();

        var matches = new[]
        {
            Played(winner, x, 2, 0), Played(winner, x, 0, 1), Played(winner, x, 1, 2),
            Played(drawer, x, 1, 1), Played(drawer, x, 1, 1), Played(drawer, x, 1, 1),
        };

        var strength = new Dictionary<Guid, double> { [winner] = 1, [drawer] = 99, [x] = 50 };

        var table = LeaguePhaseTable.Build([drawer, winner, x], matches, strength);

        // x took nine points off the pair and tops the table; the two level on
        // points, difference and goals are split by wins, not strength.
        Assert.Equal([x, winner, drawer], table.Select(r => r.TeamId));
    }

    [Fact]
    public void UnplayedMatchesDoNotCount()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var pending = new Match { HomeTeamId = a, AwayTeamId = b, HomeGoals = 0, AwayGoals = 0, Round = CupRound.LeaguePhase };

        var table = LeaguePhaseTable.Build([a, b], [pending], new Dictionary<Guid, double> { [a] = 1, [b] = 2 });

        Assert.All(table, r => Assert.Equal(0, r.Played));
        Assert.Equal(b, table[0].TeamId);
    }
}
