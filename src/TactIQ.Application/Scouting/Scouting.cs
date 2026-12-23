using TactIQ.Domain.Entities;

namespace TactIQ.Application.Scouting;

/// <summary>
/// What the manager believes of a player he has not had watched: his real
/// numbers, each off by a fixed amount of its own. The error belongs to the
/// player, so the same estimate comes back on every screen and every visit;
/// only a scout's report replaces it.
/// </summary>
public static class Scouting
{
    /// <summary>What sending a scout costs.</summary>
    public const decimal Cost = 100_000m;

    /// <summary>Reports that can be on their way at once: the scouting staff is small.</summary>
    public const int MaxPending = 3;

    /// <summary>How far the estimate of a rating may be from the truth.</summary>
    public const int OverallError = 4;

    /// <summary>How far the estimate of an attribute may be from the truth.</summary>
    public const int AttributeError = 6;

    /// <summary>The estimated rating.</summary>
    public static int Overall(Player player) =>
        Math.Clamp(player.Overall + Offset(player.Id, 0, OverallError), 40, 99);

    /// <summary>
    /// An estimated attribute. A zero stays zero: an outfield player has no
    /// goalkeeping numbers to guess at.
    /// </summary>
    public static int Attribute(Player player, int value, int salt) =>
        value == 0 ? 0 : Math.Clamp(value + Offset(player.Id, salt, AttributeError), 1, 99);

    /// <summary>A fixed offset in [-span, span] for this player and this number.</summary>
    public static int Offset(Guid id, int salt, int span)
    {
        // A hash of our own over the id's bytes, so the estimate is the same in
        // every process and on every machine.
        unchecked
        {
            var hash = (uint)(2166136261 + salt * 16777619);
            foreach (var b in id.ToByteArray())
                hash = (hash ^ b) * 16777619;

            return (int)(hash % (uint)(2 * span + 1)) - span;
        }
    }
}
