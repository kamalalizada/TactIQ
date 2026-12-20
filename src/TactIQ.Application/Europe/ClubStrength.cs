using TactIQ.Domain.Entities;

namespace TactIQ.Application.Europe;

public static class ClubStrength
{
    /// <summary>
    /// The average rating of a club's starting eleven. It ranks clubs when
    /// there is no table to go on yet, and seeds the European draw.
    /// The club's players must be loaded.
    /// </summary>
    public static double Of(Team team)
    {
        var starters = team.Players.Where(p => p.IsStarter).ToList();
        return starters.Count == 0 ? 0 : starters.Average(p => p.Overall);
    }
}
