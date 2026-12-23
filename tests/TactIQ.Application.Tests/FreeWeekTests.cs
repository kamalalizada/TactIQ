using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>A week with no league round heals a knock but serves no ban.</summary>
public class FreeWeekTests
{
    [Fact]
    public void AFreeWeekHealsAnInjuryButLeavesABanToBeServed()
    {
        var player = new Player
        {
            Id = Guid.NewGuid(), Name = "X", MatchesInjured = 2, Injury = InjuryKind.Muscle, MatchesSuspended = 1,
        };

        SquadAftermath.TickWeek([player], servesBans: false);

        Assert.Equal(1, player.MatchesInjured);
        Assert.Equal(1, player.MatchesSuspended);

        SquadAftermath.TickWeek([player]);

        Assert.Equal(0, player.MatchesInjured);
        Assert.Equal(InjuryKind.None, player.Injury);
        Assert.Equal(0, player.MatchesSuspended);
    }
}
