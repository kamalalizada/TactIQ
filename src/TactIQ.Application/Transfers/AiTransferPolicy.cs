using TactIQ.Application.Finances;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Transfers;

/// <summary>
/// How a club run by the computer does business.
///
/// A club does not sell on price alone. It asks what the player is to the side:
/// the one who makes the difference is not for sale at any sensible figure, a
/// regular goes for a clear premium, and a reserve is let go for close to his
/// value. It also asks who is left — a club will not sell its last fit
/// centre-back however good the money is.
/// </summary>
public static class AiTransferPolicy
{
    /// <summary>What a club wants above the asking price, by how much it needs the player.</summary>
    private const decimal StarPremium = 1.80m;
    private const decimal RegularPremium = 1.35m;
    private const decimal ReservePremium = 1.00m;

    /// <summary>
    /// A player this far below his club's best is a reserve; this far above its
    /// average is the one it is built around.
    /// </summary>
    public const int StarMargin = 2;

    public readonly record struct Verdict(bool Accepted, string? Reason);

    /// <summary>What the selling club makes of a bid.</summary>
    public static Verdict ConsiderOffer(Player player, Team club, decimal amount)
    {
        if (SquadLimits.WhyCannotSell(club, player) is { } kept)
            return new Verdict(false, kept);

        var asking = AskingPrice(player, club);

        if (amount < asking)
            return new Verdict(false, $"Klub {Money(asking)} istəyir.");

        return new Verdict(true, null);
    }

    /// <summary>
    /// What this club would take for this player. It is the market value marked
    /// up by how much the side depends on him, so the same player costs more to
    /// prise out of a squad that has nobody else like him; less if he has
    /// asked to leave, since every buyer knows it.
    /// </summary>
    public static decimal AskingPrice(Player player, Team club)
    {
        var value = PlayerValuation.Of(player, club.LeagueKey);
        var premium = StandingOf(player, club) switch
        {
            Standing.Star => StarPremium,
            Standing.Regular => RegularPremium,
            _ => ReservePremium
        };

        if (player.HasRequestedTransfer)
            premium *= TransferRequests.PriceCut;

        return Math.Round(value * premium / 100_000m) * 100_000m;
    }

    private enum Standing { Star, Regular, Reserve }

    /// <summary>
    /// Whether this is a player the club is built around. A computer club does
    /// not sell one to another computer club; only a manager's bid can tempt
    /// it, at the star's premium.
    /// </summary>
    public static bool IsKeyPlayer(Player player, Team club) => StandingOf(player, club) == Standing.Star;

    /// <summary>A player below the squad's average: one the club can spare.</summary>
    public static bool IsReserve(Player player, Team club) => StandingOf(player, club) == Standing.Reserve;

    /// <summary>
    /// Whether a club can pay this player's wage. It can if its income still
    /// covers the bill with him in it, or if what is left after the fee pays
    /// the shortfall until the season ends.
    /// </summary>
    public static bool CanAffordWages(Team buyer, Player player, decimal fee, int weeksLeft)
    {
        var net = buyer.WeeklyIncome - Wages.WageBill(buyer.Players) - Wages.WeeklyFor(player, buyer.LeagueKey);
        return net >= 0 || buyer.Budget - fee >= -net * Math.Max(1, weeksLeft);
    }

    /// <summary>How far below his own club's eleven a regular will drop to join another.</summary>
    public const double StepDown = 3.0;

    /// <summary>
    /// Whether a player would join this club. A reserve goes wherever he will
    /// play; a regular will not step down to a clearly weaker side.
    /// </summary>
    public static bool WouldJoin(Player player, Team seller, Team buyer) =>
        StandingOf(player, seller) == Standing.Reserve
        || ElevenStrength(buyer) >= ElevenStrength(seller) - StepDown;

    /// <summary>The average rating of a club's starting eleven.</summary>
    public static double ElevenStrength(Team club) =>
        club.Players.Where(p => p.IsStarter).Select(p => (double)p.Overall).DefaultIfEmpty(0).Average();

    private static Standing StandingOf(Player player, Team club)
    {
        var squad = club.Players;

        if (squad.Count == 0)
            return Standing.Regular;

        var best = squad.Max(p => p.Overall);
        var average = squad.Average(p => p.Overall);

        if (player.Overall >= best - StarMargin)
            return Standing.Star;

        return player.Overall >= average ? Standing.Regular : Standing.Reserve;
    }

    /// <summary>
    /// What a club would pay for a player it wants: enough over the asking
    /// price to be taken seriously, and never more than it has.
    /// </summary>
    public static decimal BidFor(Player player, Team seller, Team buyer, Random random)
    {
        var asking = AskingPrice(player, seller);
        var keen = 1.00m + (decimal)random.NextDouble() * 0.15m;

        return Math.Min(buyer.Budget, Math.Round(asking * keen / 100_000m) * 100_000m);
    }

    /// <summary>
    /// What a club bids for one of the manager's players, given what the
    /// manager paid for him this year, if anything.
    ///
    /// A player is priced in the league of the club he plays for, so a player
    /// bought from a poorer league is worth more the moment he arrives. Left
    /// alone, that is a sure profit: buy in Turkey, take the first English bid.
    /// Until the summer no club offers more than the manager paid. After it the
    /// player is priced in his new league like anyone else, by which time he
    /// has been paid a season's wages and is a year older (docs/decisions.md, Q32).
    /// A free signing carries no fee to hold the bid to, and is left alone.
    /// </summary>
    public static decimal ResaleBid(decimal bid, decimal? paidThisYear) =>
        paidThisYear is { } paid && paid > 0 ? Math.Min(bid, paid) : bid;

    /// <summary>
    /// Whether this club would want this player at all: he has to be better
    /// than what it already has in that position, and within its means.
    /// </summary>
    public static bool Wants(Player player, Team buyer)
    {
        if (!SquadLimits.CanBuy(buyer))
            return false;

        var bestInPosition = buyer.Players
            .Where(p => p.Position == player.Position)
            .Select(p => p.Overall)
            .DefaultIfEmpty(0)
            .Max();

        return player.Overall > bestInPosition;
    }

    /// <summary>
    /// The line this club is weakest in, which is where it will shop. Null when
    /// its squad is already full and nothing needs doing.
    /// </summary>
    public static Position? WeakestLine(Team club)
    {
        if (!SquadLimits.CanBuy(club))
            return null;

        var lines = club.Players
            .GroupBy(p => p.Position)
            .Select(g => (Position: g.Key, Strength: g.OrderByDescending(p => p.Overall)
                                                      .Take(4)
                                                      .Average(p => p.Overall)))
            .ToList();

        return lines.Count == 0 ? null : lines.OrderBy(l => l.Strength).First().Position;
    }

    /// <summary>What a computer club is shopping for: a line, and how good and how young the player must be.</summary>
    public readonly record struct Need(Position Line, int MinOverall, int MaxAge);

    /// <summary>A starter this old is due a successor.</summary>
    public const int AgeingStarter = 32;

    /// <summary>A successor is bought this young or younger.</summary>
    public const int SuccessorAge = 28;

    /// <summary>The oldest a club will buy for anything else.</summary>
    public const int OldestSigning = 31;

    /// <summary>How much better than the weakest starter in a line a signing must be.</summary>
    public const int UpgradeMargin = 2;

    /// <summary>
    /// What a computer club needs most, in the order a real one would see to
    /// it: a line too thin to cover an injury, then a successor for an ageing
    /// starter, then an upgrade where its eleven is weakest. Null when its
    /// squad is full.
    /// </summary>
    public static Need? NeedOf(Team club, Random random)
    {
        if (!SquadLimits.CanBuy(club))
            return null;

        var starters = club.Players.Where(p => p.IsStarter).ToList();
        if (starters.Count == 0)
            return null;

        var core = (int)Math.Round(starters.Average(p => p.Overall));

        foreach (var line in Enum.GetValues<Position>())
        {
            if (club.Players.Count(p => p.Position == line) <= SquadLimits.FloorFor(line))
                return new Need(line, core - 4, OldestSigning);
        }

        var ageing = starters.Where(p => p.Age >= AgeingStarter).OrderByDescending(p => p.Overall).FirstOrDefault();
        if (ageing is not null && random.NextDouble() < 0.4)
            return new Need(ageing.Position, ageing.Overall - 1, SuccessorAge);

        var weakest = starters.OrderBy(p => p.Overall).First();
        return new Need(weakest.Position, weakest.Overall + UpgradeMargin, OldestSigning);
    }

    /// <summary>Matches out from which an injury to a regular sends a club to the winter market.</summary>
    public const int LongInjury = 8;

    /// <summary>How far below the injured man a fit deputy may be and still cover for him.</summary>
    public const int CoverMargin = 4;

    /// <summary>How far below the injured man a replacement may be.</summary>
    public const int ReplacementMargin = 3;

    /// <summary>
    /// A need that cannot wait for the summer: one of the club's eleven best
    /// players out for <see cref="LongInjury"/> matches or more, with no fit
    /// deputy in his line within <see cref="CoverMargin"/> of him outside the
    /// eleven. The best such man is replaced first. Null when nothing is that
    /// urgent, or the squad is full.
    /// </summary>
    public static Need? UrgentNeed(Team club)
    {
        if (!SquadLimits.CanBuy(club))
            return null;

        var regulars = club.Players.OrderByDescending(p => p.Overall).Take(11).Select(p => p.Id).ToHashSet();
        var injuredRegulars = club.Players
            .Where(p => regulars.Contains(p.Id) && p.MatchesInjured >= LongInjury)
            .OrderByDescending(p => p.Overall);

        foreach (var injured in injuredRegulars)
        {
            var covered = club.Players.Any(c => c.Id != injured.Id && c.Position == injured.Position && c.IsAvailable
                                                && !regulars.Contains(c.Id)
                                                && c.Overall >= injured.Overall - CoverMargin);
            if (!covered)
                return new Need(injured.Position, injured.Overall - ReplacementMargin, OldestSigning);
        }

        return null;
    }

    private static string Money(decimal amount) => amount >= 1_000_000m
        ? $"{amount / 1_000_000m:0.#} mln €"
        : $"{amount / 1_000m:0} min €";
}
