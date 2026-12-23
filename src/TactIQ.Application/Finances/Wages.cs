using TactIQ.Domain.Entities;

namespace TactIQ.Application.Finances;

/// <summary>
/// What players are paid and what clubs earn to pay them.
///
/// A wage follows the player's level and the league's money rather than his
/// market value: value leans on age, so a gifted nineteen-year-old is worth a
/// fortune and paid little, and a thirty-three-year-old the reverse. The curve
/// is steep at the top, as it is in the real game, so a star costs several
/// times what a good regular does.
/// </summary>
public static class Wages
{
    /// <summary>A year's pay for a 75-rated player in the Premier League.</summary>
    private const double BaseYearly = 4_000_000;

    /// <summary>Rating points over which pay grows by a factor of e.</summary>
    private const double Steepness = 7.0;

    private const int ReferenceRating = 75;

    /// <summary>A first contract: a youngster is paid this share of the curve.</summary>
    private const double YouthShare = 0.6;

    public const int YouthAge = 21;

    public const decimal MinimumWeekly = 1_000m;

    /// <summary>
    /// A club starts out earning this much more than its wage bill, so one
    /// that keeps its squad makes a modest profit and the prize money comes
    /// on top.
    /// </summary>
    public const decimal IncomeOverWages = 1.10m;

    /// <summary>The most a season's finish can move a club's income, either way.</summary>
    public const decimal MaxIncomeSwing = 0.05m;

    private static readonly Dictionary<string, double> LeagueFactor = new(StringComparer.OrdinalIgnoreCase)
    {
        ["England"] = 1.0,
        ["Spain"] = 0.75,
        ["Germany"] = 0.7,
        ["Italy"] = 0.7,
        ["France"] = 0.6,
        ["Turkey"] = 0.5,
        ["Portugal"] = 0.35,
        ["Netherlands"] = 0.35,
        ["Belgium"] = 0.3,
        ["Scotland"] = 0.25,
        ["Austria"] = 0.25,
        ["Switzerland"] = 0.25,
        ["Denmark"] = 0.2
    };

    private const double DefaultFactor = 0.3;

    /// <summary>What a second division pays against its country's top flight.</summary>
    public const double SecondDivisionShare = 0.3;

    /// <summary>The factor for a league key: "England", or "England 2" for the tier below.</summary>
    private static double FactorFor(string? league)
    {
        if (league is null)
            return DefaultFactor;

        var (country, division) = LeagueKeys.Split(league);
        var top = LeagueFactor.TryGetValue(country, out var f) ? f : DefaultFactor;
        return division <= 1 ? top : top * SecondDivisionShare;
    }

    /// <summary>What a player of this level and age is paid each week in this league.</summary>
    public static decimal WeeklyFor(int overall, int age, string? league)
    {
        var factor = FactorFor(league);
        var yearly = factor * BaseYearly * Math.Exp((overall - ReferenceRating) / Steepness);
        if (age <= YouthAge)
            yearly *= YouthShare;

        var weekly = (decimal)(yearly / 52);
        return Math.Max(MinimumWeekly, Math.Round(weekly / 500m) * 500m);
    }

    public static decimal WeeklyFor(Player player, string? league) =>
        WeeklyFor(player.Overall, player.Age, league);

    /// <summary>
    /// A club going up or down. Its income moves to the new league's level,
    /// by the same share its wages go by. Going down, every contract's
    /// relegation clause cuts the wage by that share too, so the club is no
    /// poorer for its wage bill than it was; going up, the wages stay and new
    /// contracts are signed at the new league's rate.
    /// </summary>
    public static void ChangeDivision(Team club, int division)
    {
        var before = club.LeagueKey;
        club.Division = division;
        var share = (decimal)(FactorFor(club.LeagueKey) / FactorFor(before));
        if (share == 1m)
            return;

        club.WeeklyIncome = Math.Round(club.WeeklyIncome * share / 1_000m) * 1_000m;

        if (share < 1m)
            foreach (var player in club.Players)
                player.Wage = Math.Max(MinimumWeekly, Math.Round(player.Wage * share / 500m) * 500m);
    }

    public static decimal WageBill(IEnumerable<Player> squad) => squad.Sum(p => p.Wage);

    /// <summary>What a club earns each week when a save begins.</summary>
    public static decimal StartingIncome(decimal wageBill) =>
        Math.Round(wageBill * IncomeOverWages / 1_000m) * 1_000m;

    /// <summary>
    /// Next season's income after this one's finish. A club that beats the
    /// place its eleven was expected to take earns more, one that falls short
    /// less — measured against expectation rather than the table itself, so a
    /// small club finishing last, as expected, is not made poorer every year.
    /// </summary>
    public static decimal IncomeAfter(decimal income, int expected, int finished, int teamCount)
    {
        if (teamCount <= 1 || expected <= 0 || finished <= 0)
            return income;

        var beat = (decimal)(expected - finished) / (teamCount - 1);
        var swing = Math.Clamp(beat * 2 * MaxIncomeSwing, -MaxIncomeSwing, MaxIncomeSwing);
        return Math.Round(income * (1 + swing) / 1_000m) * 1_000m;
    }

    /// <summary>
    /// Where each club's eleven ranks in its league, strongest first: what the
    /// board expects of it and what its finish will be measured against.
    /// </summary>
    public static Dictionary<Guid, int> ExpectedFinishes(IEnumerable<Team> league) =>
        league
            .OrderByDescending(t => t.TeamOverall)
            .ThenBy(t => t.Name, StringComparer.Ordinal)
            .Select((t, i) => (t.Id, Rank: i + 1))
            .ToDictionary(x => x.Id, x => x.Rank);
}
