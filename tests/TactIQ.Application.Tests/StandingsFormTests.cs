using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Tests;

/// <summary>The form column: a club's last five results, oldest first.</summary>
public class StandingsFormTests
{
    private static readonly Guid Us = Guid.NewGuid();
    private static readonly Guid Them = Guid.NewGuid();

    private static Match Game(int week, bool home, int ours, int theirs, bool played = true, int day = 6) => new()
    {
        WeekNumber = week, Day = day, IsPlayed = played,
        HomeTeamId = home ? Us : Them, AwayTeamId = home ? Them : Us,
        HomeGoals = home ? ours : theirs, AwayGoals = home ? theirs : ours,
    };

    [Fact]
    public void TheLastFivePlayedReadOldestToLatest()
    {
        var matches = new[]
        {
            Game(1, true, 0, 3),   // dropped: six played
            Game(7, false, 2, 2),
            Game(2, true, 1, 0),
            Game(3, false, 0, 1),
            Game(5, true, 4, 0),
            Game(6, false, 1, 0),
            Game(8, true, 5, 0, played: false),
        };

        Assert.Equal("WLWWD", StandingsForm.Of(Us, matches));
    }

    [Fact]
    public void AClubThatHasNotPlayedHasNoForm()
    {
        Assert.Equal("", StandingsForm.Of(Us, [Game(1, true, 1, 0, played: false)]));
        Assert.Equal("L", StandingsForm.Of(Them, [Game(1, true, 1, 0)]));
    }
}
