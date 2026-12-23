using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Finances;

/// <summary>
/// The shirt sponsor. Each season a club chooses one of three deals of the
/// same rough worth: a sure sum, a smaller one with a bonus for each league
/// win, or a little now and a large bonus for finishing where its squad is
/// expected to or higher. Whatever it pays goes in the books under Sponsor.
/// </summary>
public static class Sponsorship
{
    /// <summary>The offers stay open to the end of this season week; then a club still without one signs the sure deal.</summary>
    public const int Deadline = 3;

    /// <summary>A deal's worth, in weeks of the club's income.</summary>
    public const decimal WeeksOfIncome = 6m;

    /// <summary>
    /// The share of the weekly income that is the sponsor's and so no longer
    /// paid each week: over the 46 weeks of a season it comes to the deal's
    /// worth, so a sponsor changes when and how surely the money comes, not
    /// how much there is.
    /// </summary>
    public const decimal WeeklyShare = 0.13m;

    /// <summary>The share of the worth paid at signing, by deal.</summary>
    public static decimal SigningShare(SponsorDeal deal) => deal switch
    {
        SponsorDeal.Fixed => 1.0m,
        SponsorDeal.PerWin => 0.5m,
        SponsorDeal.Finish => 0.4m,
        _ => 0m
    };

    /// <summary>
    /// What the league wins pay together if a club won every match: a club
    /// that wins 42% of its games comes out level with the sure deal.
    /// </summary>
    public const decimal AllWinsShare = 1.2m;

    /// <summary>A season's worth of the sponsor to this club.</summary>
    public static decimal Worth(Team club) => Round(club.WeeklyIncome * WeeksOfIncome);

    public static decimal SigningFee(Team club, SponsorDeal deal) => Round(Worth(club) * SigningShare(deal));

    /// <summary>The bonus for one league win, in a league of so many clubs.</summary>
    public static decimal WinBonus(Team club, int leagueSize) =>
        leagueSize < 2 ? 0m : Round(Worth(club) * AllWinsShare / (2 * (leagueSize - 1)));

    /// <summary>
    /// The finish bonus. Meeting the expected place pays 0.9 of the worth and
    /// each place higher a tenth more, up to five; missing it by one or two
    /// places pays 0.3; anything worse pays nothing.
    /// </summary>
    public static decimal FinishBonus(Team club, int finish, int expected)
    {
        if (expected <= 0)
            return 0m;
        var share = finish <= expected
            ? 0.9m + 0.1m * Math.Min(5, expected - finish)
            : finish - expected <= 2 ? 0.3m : 0m;
        return Round(Worth(club) * share);
    }

    /// <summary>Signs a deal: the club's choice for the season, and the signing fee in the bank.</summary>
    public static void Sign(Team club, SponsorDeal deal)
    {
        if (deal == SponsorDeal.None)
            throw new ArgumentException("A club signs a deal, not none.", nameof(deal));
        club.SponsorDeal = deal;
        Pay(club, SigningFee(club, deal));
    }

    /// <summary>Money from the sponsor: into the budget and under its heading.</summary>
    public static void Pay(Team club, decimal amount)
    {
        club.Budget += amount;
        club.Ledger.Sponsor += amount;
    }

    /// <summary>Whether a club may still choose, in this season week.</summary>
    public static bool IsOpen(Team club, int seasonWeek) =>
        club.SponsorDeal == SponsorDeal.None && seasonWeek < Deadline;

    public static string Title(SponsorDeal deal) => deal switch
    {
        SponsorDeal.Fixed => "Sabit məbləğ",
        SponsorDeal.PerWin => "Qələbə bonusu",
        SponsorDeal.Finish => "Yer bonusu",
        _ => "İmzalanmayıb"
    };

    /// <summary>What a deal pays this club, in words.</summary>
    public static string Describe(Team club, SponsorDeal deal, int leagueSize) => deal switch
    {
        SponsorDeal.Fixed => "Bütün məbləğ imzalananda ödənir. Risk yoxdur.",
        SponsorDeal.PerWin =>
            $"İmzalananda yarısı, sonra liqada hər qələbəyə €{WinBonus(club, leagueSize):N0}. Liqa matçlarının 42%-dən çoxunu udsanız, sabit məbləğdən çox qazanırsınız.",
        SponsorDeal.Finish =>
            $"İmzalananda az, mövsüm sonunda gözlənilən {club.ExpectedFinish}. yeri tutsanız və ya keçsəniz böyük bonus. 1–2 yer aşağı bitirsəniz kiçik bonus, daha aşağı bitirsəniz bonus yoxdur.",
        _ => ""
    };

    private static decimal Round(decimal amount) => Math.Round(amount / 1000m) * 1000m;
}
