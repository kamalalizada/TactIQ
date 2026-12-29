using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Transfers;

/// <summary>
/// What a player is worth on the market.
///
/// Football's prices are not linear in ability: the gap between a good player
/// and a very good one costs far more than the gap between an average player
/// and a good one, because there are only so many of the very good ones. So
/// the rating is raised to a power rather than scaled, and the result is then
/// bent by age — a 22-year-old at the same rating is an asset for a decade,
/// while a 34-year-old is a season or two and then nothing — by position, and
/// by the league he plays in, since the same player costs more in a league
/// with more money in it.
///
/// Every player is priced this way, whatever figure the seed data carries for
/// him: the game's prices are its own (docs/decisions.md, Q31).
/// </summary>
public static class PlayerValuation
{
    /// <summary>The rating the curve starts from.</summary>
    private const int Floor = 55;

    /// <summary>Euros the curve gives a player at the floor, before age, position and league.</summary>
    private const decimal Base = 300_000m;

    /// <summary>
    /// The rating where the climb slows. Below it each point adds about a fifth
    /// again; above it about a seventh, as in the real market, where the price
    /// of the very best rises more slowly than the step from ordinary to good.
    /// </summary>
    private const int Bend = 76;

    private const double SteepnessBelow = 1.21;

    private const double SteepnessAbove = 1.14;

    /// <summary>The least anybody is priced at.</summary>
    private const decimal Minimum = 100_000m;

    /// <summary>Nobody is priced beyond this, however the numbers fall.</summary>
    private const decimal Ceiling = 200_000_000m;

    /// <summary>
    /// What each league does to a price, by league key ("England", or
    /// "England 2" for the tier below). Kamal's figures, 2026-12-29: Italy,
    /// Germany and France raised to 1.00 the same day.
    /// </summary>
    private static readonly Dictionary<string, double> LeagueFactor = new(StringComparer.OrdinalIgnoreCase)
    {
        ["England"] = 1.10,
        ["Spain"] = 1.05,
        ["Italy"] = 1.00,
        ["Germany"] = 1.00,
        ["France"] = 1.00,
        ["Portugal"] = 0.70,
        ["Netherlands"] = 0.70,
        ["Belgium"] = 0.60,
        ["Scotland"] = 0.55,
        ["Austria"] = 0.55,
        ["Switzerland"] = 0.55,
        ["Turkey"] = 0.50,
        ["Denmark"] = 0.40,
        ["England 2"] = 0.35,
        ["Spain 2"] = 0.32,
        ["Italy 2"] = 0.30,
        ["Germany 2"] = 0.28,
        ["France 2"] = 0.25
    };

    /// <summary>A league the table does not name: a newly added one, or none at all.</summary>
    private const double DefaultLeagueFactor = 0.50;

    /// <summary>What a player is worth at the club he plays for.</summary>
    public static decimal Of(Player player, string? league) =>
        Of(player.Overall, player.Age, player.Position, league);

    public static decimal Of(int overall, int age, Position position, string? league) =>
        Price(overall, age, position, FactorFor(league));

    /// <summary>
    /// Carries a stored market value through a change of rating or age, by the
    /// same proportion the formula moves. The figure is no longer what the
    /// game prices by; it is kept up to date so that it still means something
    /// should the game go back to it.
    /// </summary>
    public static decimal Revalue(decimal marketValue, int overallBefore, int ageBefore,
        int overallAfter, int ageAfter, Position position)
    {
        if (marketValue <= 0)
            return marketValue;

        var before = Price(overallBefore, ageBefore, position, 1.0);
        var after = Price(overallAfter, ageAfter, position, 1.0);
        var moved = marketValue * after / before;

        return Math.Max(Minimum, Math.Round(moved / 100_000m) * 100_000m);
    }

    /// <summary>The factor for a league key; see <see cref="LeagueFactor"/>.</summary>
    public static double FactorFor(string? league) =>
        league is not null && LeagueFactor.TryGetValue(league, out var factor)
            ? factor
            : DefaultLeagueFactor;

    private static decimal Price(int overall, int age, Position position, double league)
    {
        var below = Math.Min(Math.Max(overall, Floor), Bend) - Floor;
        var above = Math.Max(overall - Bend, 0);

        var ability = (decimal)(Math.Pow(SteepnessBelow, below) * Math.Pow(SteepnessAbove, above)) * Base;
        var value = ability * (decimal)(AgeFactor(age) * PositionFactor(position) * league);

        // Prices are quoted in round numbers, not to the euro.
        var rounded = Math.Round(value / 100_000m) * 100_000m;

        return Math.Clamp(rounded, Minimum, Ceiling);
    }

    /// <summary>
    /// The highest rating anyone could be and still cost no more than this.
    ///
    /// Price rises with rating whatever the age, position or league, so a
    /// ceiling on the fee is also a ceiling on the ability — which is what lets
    /// a search narrow by price in the database, where the price itself cannot
    /// be worked out. It is deliberately generous: the cheapest player at that
    /// rating is the one it allows for, and anyone priced over the ceiling is
    /// dropped afterwards.
    /// </summary>
    public static int HighestRatingUnder(decimal ceiling)
    {
        if (ceiling <= Minimum)
            return Floor;

        // The cheapest a player of a given rating can be is one at the very end
        // of his career, in goal, in the poorest league. Searching from the top
        // down for the first rating whose cheapest example fits keeps everyone
        // affordable.
        for (var overall = 99; overall > Floor; overall--)
        {
            if (Cheapest(overall) <= ceiling)
                return overall;
        }

        return Floor;
    }

    /// <summary>
    /// The least anybody of this rating could cost, whatever his age, whatever
    /// he plays and wherever he plays it.
    /// </summary>
    private static decimal Cheapest(int overall)
    {
        var poorest = Math.Min(DefaultLeagueFactor, LeagueFactor.Values.Min());
        var lowest = decimal.MaxValue;

        foreach (var age in new[] { 18, 24, 30, 34, 40 })
        foreach (var position in Enum.GetValues<Position>())
            lowest = Math.Min(lowest, Price(overall, age, position, poorest));

        return lowest;
    }

    /// <summary>
    /// What age does to a price. A player comes into their worth in their
    /// early twenties, holds it to about twenty-seven, and then loses it — at
    /// first slowly, and after thirty quickly, because a buying club is paying
    /// for the seasons still to come.
    /// </summary>
    private static double AgeFactor(int age) => age switch
    {
        <= 19 => 1.30,
        20 => 1.28,
        21 => 1.25,
        22 => 1.18,
        23 => 1.10,
        >= 24 and <= 27 => 1.00,
        28 => 0.92,
        29 => 0.82,
        30 => 0.68,
        31 => 0.54,
        32 => 0.42,
        33 => 0.30,
        34 => 0.21,
        35 => 0.14,
        _ => 0.08
    };

    /// <summary>
    /// What the position does. Goals are the scarcest thing in football and
    /// priced accordingly, with the midfielders who make them close behind;
    /// goalkeepers last longer and change hands for less, so the same rating
    /// costs a club rather less in goal than up front.
    /// </summary>
    private static double PositionFactor(Position position) => position switch
    {
        Position.GK => 0.75,
        Position.DEF => 0.92,
        Position.MID => 1.10,
        _ => 1.15
    };
}
