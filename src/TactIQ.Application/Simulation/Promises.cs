using TactIQ.Domain.Entities;

namespace TactIQ.Application.Simulation;

/// <summary>
/// The manager can tell an unhappy player he will play in the next match.
/// The player takes heart at once; if the promise is kept he is happier
/// still, and if he is fit and left out he takes it badly and believes no
/// further promise that season. It is a second way, besides simply picking
/// him, to bring round a player who wants to leave, and it can go wrong.
/// </summary>
public static class Promises
{
    /// <summary>What the promise itself does to his morale.</summary>
    public const int Lift = 8;

    /// <summary>What a kept promise adds, on top of what the match does.</summary>
    public const int Kept = 4;

    /// <summary>What a broken one takes away.</summary>
    public const int Broken = -12;

    /// <summary>Why the manager cannot make this player a promise now, or null if he can.</summary>
    public static string? WhyNot(Player player) =>
        player.PromiseBrokenWeek > 0 ? $"{player.Name} bu mövsüm sözünüzə artıq inanmır."
        : player.PlayingTimePromised ? $"{player.Name} artıq söz alıb: növbəti matçda oynamalıdır."
        : !player.IsAvailable ? $"{player.Name} növbəti matçda oynaya bilməz."
        : player.Morale >= PlayerSpirit.NeutralMorale ? $"{player.Name} razıdır, sözə ehtiyacı yoxdur."
        : null;

    public static void Make(Player player)
    {
        player.PlayingTimePromised = true;
        player.Morale = PlayerSpirit.ClampMorale(player.Morale + Lift);
    }

    /// <summary>
    /// Settles a promise after a match of his club's: kept if he played,
    /// broken if he was fit and did not. Returns the change to his morale.
    /// </summary>
    public static int Settle(Player player, bool played, int week)
    {
        if (!player.PlayingTimePromised)
            return 0;

        if (played)
        {
            player.PlayingTimePromised = false;
            return Kept;
        }

        if (!player.IsAvailable)
            return 0; // Hurt or banned since: the promise waits for a match he can play.

        player.PlayingTimePromised = false;
        player.PromiseBrokenWeek = Math.Max(1, week);
        return Broken;
    }

    /// <summary>A new season wipes the slate.</summary>
    public static void NewSeason(Player player)
    {
        player.PlayingTimePromised = false;
        player.PromiseBrokenWeek = 0;
    }
}
