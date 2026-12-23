using TactIQ.Application.Finances;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Transfers;

/// <summary>
/// A player who has been unhappy for weeks asks to leave.
///
/// Morale already costs a side on the pitch and stops a player renewing; this
/// is where it reaches the market. Once he has asked, other clubs come in for
/// him sooner and his club can ask less for him, because everyone knows he
/// wants to go. If the manager plays him and he is content again, he takes it
/// back. Only the manager's club is watched: a computer club picks its best
/// eleven, so its regulars do not sit long enough to ask.
/// </summary>
public static class TransferRequests
{
    /// <summary>Below this he is unhappy: the mark at which he stops talking about a new contract.</summary>
    public const int UnhappyMorale = Contracts.RefusesBelowMorale;

    /// <summary>Weeks in a row below it before he asks to leave.</summary>
    public const int WeeksBeforeRequest = 4;

    /// <summary>From this morale he is content again and takes his request back.</summary>
    public const int ContentMorale = 55;

    /// <summary>What a club asks for a player who has asked to leave, against what it would ask otherwise.</summary>
    public const decimal PriceCut = 0.85m;

    /// <summary>
    /// A club comes in for a player who wants to leave if he is no more than
    /// this much worse than its best in his position: as a starter or close to
    /// one, not only as an outright upgrade.
    /// </summary>
    public const int SuitorReach = 3;

    public enum Change { None, Requested, Withdrawn }

    /// <summary>
    /// A week's verdict on one player. <paramref name="expectsToPlay"/> is
    /// whether he is among the players his squad's pecking order says should
    /// be playing: a youngster at the back of the queue does not ask to leave.
    /// </summary>
    public static Change Week(Player player, bool expectsToPlay)
    {
        if (player.HasRequestedTransfer)
        {
            if (player.Morale < ContentMorale)
                return Change.None;

            player.TransferRequestClubId = null;
            player.WeeksUnhappy = 0;
            return Change.Withdrawn;
        }

        // A request made at a club he has since left lapses.
        player.TransferRequestClubId = null;

        if (player.Morale >= UnhappyMorale)
        {
            player.WeeksUnhappy = 0;
            return Change.None;
        }

        player.WeeksUnhappy++;

        if (!expectsToPlay || player.IsOnLoan || player.WeeksUnhappy < WeeksBeforeRequest)
            return Change.None;

        player.TransferRequestClubId = player.TeamId;
        return Change.Requested;
    }

    /// <summary>The week's verdict on every player at a club.</summary>
    public static void Week(Team club)
    {
        var ranks = SquadAftermath.PeckingOrder(club.Players);

        foreach (var player in club.Players)
            Week(player, ranks.GetValueOrDefault(player.Id, int.MaxValue) < PlayerSpirit.RotationPlayers);
    }

    /// <summary>Whether a club would come in for a player who has asked to leave.</summary>
    public static bool Tempts(Player player, Team buyer)
    {
        if (!SquadLimits.CanBuy(buyer))
            return false;

        var bestInPosition = buyer.Players
            .Where(p => p.Position == player.Position)
            .Select(p => p.Overall)
            .DefaultIfEmpty(0)
            .Max();

        return player.Overall >= bestInPosition - SuitorReach;
    }
}
