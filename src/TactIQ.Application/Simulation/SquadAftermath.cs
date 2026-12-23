using TactIQ.Application.Finances;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>Carries what a match did to the players back into the squad: how tired
/// they finished, who picked up a ban, and who is out injured.</summary>
public static class SquadAftermath
{
    private static readonly Random Random = new();

    public static void Apply(
        IEnumerable<Player> squad, IReadOnlyList<PlayerAftermath> aftermath, Func<Guid, int>? physioOf = null)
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
            {
                var kind = result.InjuryKind == InjuryKind.None ? InjuryKind.Knock : result.InjuryKind;
                // A better physio has a player back sooner.
                var weeks = ClubStaff.InjuryWeeks(InjuryRules.Weeks(kind, Random), physioOf?.Invoke(player.TeamId) ?? ClubStaff.Ordinary);

                // A second knock in the same week does not cut short a worse one.
                if (weeks >= player.MatchesInjured)
                {
                    player.Injury = kind;
                    player.MatchesInjured = weeks;
                }
            }
        }
    }

    /// <summary>
    /// Carries a whole match back into both squads: what <see cref="Apply(IEnumerable{Player}, IReadOnlyList{PlayerAftermath})"/>
    /// does, and then what the result did to every player's form and morale,
    /// those who sat it out included.
    /// </summary>
    public static void Apply(Match match, IReadOnlyList<PlayerAftermath> aftermath)
    {
        Apply(match.HomeTeam.Players.Concat(match.AwayTeam.Players), aftermath,
            teamId => teamId == match.HomeTeamId ? match.HomeTeam.MedicalStaff
                : teamId == match.AwayTeamId ? match.AwayTeam.MedicalStaff
                : ClubStaff.Ordinary);

        var byId = aftermath.ToDictionary(a => a.PlayerId);
        Lift(match.HomeTeam.Players, match.HomeTeam.CaptainId, match.HomeGoals - match.AwayGoals, byId, match.WeekNumber);
        Lift(match.AwayTeam.Players, match.AwayTeam.CaptainId, match.AwayGoals - match.HomeGoals, byId, match.WeekNumber);
    }

    /// <summary>
    /// Form follows the rating a player earned; morale follows the result, his
    /// own showing, and whether he was left out of a match he was fit for;
    /// and a promise of a game, kept or broken. A defeat stings less for those
    /// who played it beside their captain.
    /// </summary>
    private static void Lift(
        ICollection<Player> squad, Guid? captainId, int goalDifference,
        IReadOnlyDictionary<Guid, PlayerAftermath> byId, int week)
    {
        var ranks = PeckingOrder(squad);
        var captain = Captaincy.Of(squad, captainId);
        var cushioned = goalDifference < 0
            && captain is not null
            && byId.TryGetValue(captain.Id, out var led) && led.Minutes > 0;

        foreach (var player in squad)
        {
            int change;
            if (byId.TryGetValue(player.Id, out var played) && played.Minutes > 0)
            {
                player.SeasonAppearances++;
                if (played.Rating is { } rating)
                    player.Form = PlayerSpirit.NextForm(player.Form, rating);
                change = PlayerSpirit.MoraleAfterPlaying(goalDifference, played.Rating)
                    + Promises.Settle(player, played: true, week)
                    + (cushioned ? Captaincy.LossCushion : 0);
            }
            else if (player.IsAvailable)
                change = PlayerSpirit.MoraleAfterSittingOut(ranks[player.Id])
                    + Promises.Settle(player, played: false, week);
            else
                continue; // Injured or banned: nobody expected him to play.

            player.Morale = PlayerSpirit.ClampMorale(player.Morale + change);
        }
    }

    /// <summary>
    /// Where each player stands in his squad, 0 being the first name on the
    /// team sheet. The best keeper counts as one of the eleven who expect to
    /// play; the others do not expect to, so sitting out costs them nothing.
    /// </summary>
    public static Dictionary<Guid, int> PeckingOrder(ICollection<Player> squad)
    {
        var ranks = new Dictionary<Guid, int>();

        var keepers = squad.Where(p => p.Position == Position.GK).OrderByDescending(p => p.Overall).ToList();
        for (var i = 0; i < keepers.Count; i++)
            ranks[keepers[i].Id] = i == 0 ? 0 : PlayerSpirit.RotationPlayers;

        var outfield = squad.Where(p => p.Position != Position.GK).OrderByDescending(p => p.Overall).ToList();
        for (var i = 0; i < outfield.Count; i++)
            ranks[outfield[i].Id] = i + 1;

        return ranks;
    }

    /// <summary>Called once a week has been played: bans and knocks tick down and
    /// everyone recovers a week's condition.</summary>
    public static void RecoverWeek(IEnumerable<Player> squad, Func<Guid, int>? fitnessOf = null)
    {
        var players = squad as IReadOnlyCollection<Player> ?? squad.ToList();

        TickWeek(players);

        foreach (var player in players)
            player.Condition = Recovered(player.Condition, 7, FitnessOf(player, fitnessOf));
    }

    private static int FitnessOf(Player player, Func<Guid, int>? fitnessOf) =>
        fitnessOf?.Invoke(player.TeamId) ?? ClubStaff.Ordinary;

    /// <summary>
    /// Bans and knocks are counted in weeks, whatever else a club played in
    /// between, so a midweek European tie does not serve half a ban. Morale
    /// drifts back a little towards content each week too.
    /// </summary>
    /// <param name="servesBans">False for a week the club's league did not
    /// play: a knock heals with time, but a ban is served by missing a match.</param>
    public static void TickWeek(IEnumerable<Player> squad, bool servesBans = true)
    {
        foreach (var player in squad)
        {
            if (servesBans && player.MatchesSuspended > 0)
                player.MatchesSuspended--;

            if (player.MatchesInjured > 0 && --player.MatchesInjured == 0)
            {
                player.Injury = InjuryKind.None;
                player.Form = Math.Min(player.Form, InjuryRules.ReturnFormCap);
            }

            player.Morale = PlayerSpirit.MoraleAfterWeek(player.Morale);
        }
    }

    /// <summary>
    /// Condition comes back by the day. A week's rest is worth what a week has
    /// always been worth; a club that plays on Thursday and again on Saturday
    /// gets two days of it in between and turns out tired.
    /// </summary>
    public static void RecoverDays(IEnumerable<Player> squad, int days, Func<Guid, int>? fitnessOf = null)
    {
        if (days <= 0)
            return;

        foreach (var player in squad)
            player.Condition = Recovered(player.Condition, days, FitnessOf(player, fitnessOf));
    }

    /// <summary>
    /// A player's condition after <paramref name="days"/> of rest: each day
    /// gives back a share of what he is missing. Resting the days one call at
    /// a time comes to the same, give or take a point of rounding.
    /// </summary>
    public static int Recovered(int condition, int days, int fitnessLevel = ClubStaff.Ordinary)
    {
        if (days <= 0 || condition >= 100)
            return Math.Min(100, condition);

        var missing = (100 - condition) * Math.Pow(1 - ClubStaff.RecoveryPerDay(fitnessLevel), days);
        return Math.Min(100, 100 - (int)Math.Floor(missing));
    }
}
