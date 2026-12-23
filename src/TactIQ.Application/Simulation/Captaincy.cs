using TactIQ.Domain.Entities;

namespace TactIQ.Application.Simulation;

/// <summary>
/// The captain. The manager names one; until he does, or once his man has
/// left, the armband goes to the squad's natural leader: the best player,
/// with a little weight for years. A captain on the pitch steadies the side:
/// a half-time talk that misjudges the mood costs half as much, and those
/// who played lose less heart from a defeat.
/// </summary>
public static class Captaincy
{
    /// <summary>A year of age over 24 counts as half a point of rating when the armband is handed out.</summary>
    public const double YearsWeight = 0.5;
    public const int PrimeAge = 24;

    /// <summary>Morale given back to those who played in a defeat with their captain on the pitch: −3 becomes −1.</summary>
    public const int LossCushion = 2;

    /// <summary>What being given the armband does for a player, and having it taken away.</summary>
    public const int NamedMorale = 5;
    public const int StrippedMorale = -8;

    /// <summary>The captain: the man named, if he is still in the squad, or else the natural leader.</summary>
    public static Player? Of(IEnumerable<Player> squad, Guid? named)
    {
        var players = squad.ToList();
        return players.FirstOrDefault(p => p.Id == named) ?? Leader(players);
    }

    /// <summary>The squad's natural leader: rating, and half a point for each year past 24.</summary>
    public static Player? Leader(IEnumerable<Player> squad) => squad
        .OrderByDescending(p => p.Overall + YearsWeight * Math.Max(0, p.Age - PrimeAge))
        .ThenByDescending(p => p.Overall)
        .ThenBy(p => p.Id)
        .FirstOrDefault();

    /// <summary>A talk's harm halved, towards none; its good untouched.</summary>
    public static int Steadied(int percent) => percent < 0 ? percent / 2 : percent;

    /// <summary>Whether the side's captain is on the pitch now.</summary>
    public static bool OnPitch(MatchSide side) =>
        Of(side.Team.Players, side.Team.CaptainId) is { } captain
        && side.OnPitch.Any(p => p.Source.Id == captain.Id);
}
