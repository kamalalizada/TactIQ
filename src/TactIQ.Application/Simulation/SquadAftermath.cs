using TactIQ.Domain.Entities;

namespace TactIQ.Application.Simulation;

/// <summary>Carries what a match did to the players back into the squad: how tired
/// they finished, who picked up a ban, and who is out injured.</summary>
public static class SquadAftermath
{
    private static readonly Random Random = new();

    public static void Apply(IEnumerable<Player> squad, IReadOnlyList<PlayerAftermath> aftermath)
    {
        var byId = squad.ToDictionary(p => p.Id);

        foreach (var result in aftermath)
        {
            if (!byId.TryGetValue(result.PlayerId, out var player))
                continue;

            // A floor keeps a heavily used player weak but still usable, rather
            // than hitting zero and becoming unplayable for the rest of the season.
            player.Condition = Math.Clamp(result.Condition, 40, 100);
            player.YellowCards += result.YellowCards;

            if (result.SentOff)
                player.MatchesSuspended += EngineConstants.MatchesBannedForRedCard;

            // A run of bookings earns a ban of its own.
            if (player.YellowCards >= EngineConstants.YellowCardsForBan)
            {
                player.MatchesSuspended += 1;
                player.YellowCards -= EngineConstants.YellowCardsForBan;
            }

            if (result.Injured)
                player.MatchesInjured += Random.Next(1, 5);
        }
    }

    /// <summary>Called once a week has been played: bans and knocks tick down and
    /// everyone recovers a week's condition.</summary>
    public static void RecoverWeek(IEnumerable<Player> squad)
    {
        var players = squad as IReadOnlyCollection<Player> ?? squad.ToList();

        TickWeek(players);

        foreach (var player in players)
            player.Condition = Math.Min(100, player.Condition + EngineConstants.ConditionRecoveryPerWeek);
    }

    /// <summary>
    /// Bans and knocks are counted in weeks, whatever else a club played in
    /// between, so a midweek European tie does not serve half a ban.
    /// </summary>
    public static void TickWeek(IEnumerable<Player> squad)
    {
        foreach (var player in squad)
        {
            if (player.MatchesSuspended > 0)
                player.MatchesSuspended--;

            if (player.MatchesInjured > 0)
                player.MatchesInjured--;
        }
    }

    /// <summary>
    /// Condition comes back by the day. A week's rest is worth what a week has
    /// always been worth; a club that plays on Thursday and again on Saturday
    /// gets two days of it in between and turns out tired.
    /// </summary>
    public static void RecoverDays(IEnumerable<Player> squad, int days)
    {
        if (days <= 0)
            return;

        var recovered = ConditionForDays(days);

        foreach (var player in squad)
            player.Condition = Math.Min(100, player.Condition + recovered);
    }

    public static int ConditionForDays(int days) =>
        (int)Math.Round(days * EngineConstants.ConditionRecoveryPerWeek / 7.0, MidpointRounding.AwayFromZero);
}
