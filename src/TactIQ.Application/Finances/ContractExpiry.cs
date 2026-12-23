using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Finances;

/// <summary>
/// Where a player goes when his contract runs out and his club lets him go.
///
/// There is no pool of clubless players: a released player is picked up at
/// once by the computer club that needs his position most and where his level
/// fits, which is what happens to most such players within a summer anyway.
/// One nobody needs ends his career.
/// </summary>
public static class ContractExpiry
{
    /// <summary>How far a club's eleven may sit from his rating for him to fit there.</summary>
    public const double FitGap = 6.0;

    public static Team? Destination(Player player, Team from, IEnumerable<Team> clubs, Guid? userTeamId) =>
        clubs
            .Where(c => c.Id != from.Id && c.Id != userTeamId && SquadLimits.CanBuy(c))
            .Select(c => (Club: c, Gap: Math.Abs(c.TeamOverall - player.Overall)))
            .Where(x => x.Gap <= FitGap)
            .OrderBy(x => x.Club.Players.Count(p => p.Position == player.Position)
                          - SquadLimits.FloorFor(player.Position))
            .ThenBy(x => x.Gap)
            .ThenBy(x => x.Club.Name, StringComparer.Ordinal)
            .Select(x => x.Club)
            .FirstOrDefault();
}
