using TactIQ.Domain.Entities;

namespace TactIQ.Application.Finances;

/// <summary>
/// A club can build a new stand: money out of the budget now, a bigger gate
/// for every home match once it opens. It is the first thing besides a
/// signing that the manager can spend on, and it pays back only over
/// seasons, so it is a bet on staying.
/// </summary>
public static class Stadium
{
    /// <summary>Seats a stand adds, as a share of the ground the club started with.</summary>
    public const decimal StandSize = 0.10m;

    public const int MaxStands = 3;

    /// <summary>Weeks of building before a stand opens.</summary>
    public const int WorksWeeks = 12;

    /// <summary>
    /// Seasons of an ordinary league gate the first stand takes to pay for
    /// itself. Each further one costs more: the easy ground is built first.
    /// </summary>
    public const decimal PaybackSeasons = 5m;

    public const decimal DearerPerStand = 0.5m;

    /// <summary>How much more a ground with this many stands takes than the one the club started with.</summary>
    public static decimal Capacity(int stands) => 1m + StandSize * stands;

    /// <summary>
    /// What one more stand adds to a season of home league gates at an
    /// ordinary crowd: a tenth of the gate's share of the income.
    /// </summary>
    public static decimal SeasonGain(decimal weeklyIncome, int seasonWeeks) =>
        Math.Round(StandSize * Gate.Share * weeklyIncome * seasonWeeks / 1_000m) * 1_000m;

    /// <summary>What the next stand costs a club that has <paramref name="stands"/> already.</summary>
    public static decimal Cost(decimal weeklyIncome, int seasonWeeks, int stands) =>
        Math.Round(SeasonGain(weeklyIncome, seasonWeeks) * PaybackSeasons * (1m + DearerPerStand * stands)
                   / 100_000m) * 100_000m;

    /// <summary>A computer club builds only with this many times the price in the bank.</summary>
    public const decimal AiSpareMoney = 3m;

    /// <summary>
    /// Whether a computer club starts a stand this summer: it finished in the
    /// top third of its league, so its ground is full, and it can pay without
    /// touching the money it needs for players.
    /// </summary>
    public static bool AiBuilds(Team club, int finish, int tableSize, int seasonWeeks) =>
        club.StandWeeksLeft == 0
        && club.Stands < MaxStands
        && finish <= Math.Max(1, tableSize / 3)
        && club.Budget >= AiSpareMoney * Cost(club.WeeklyIncome, seasonWeeks, club.Stands);

    /// <summary>Pays for a stand and starts building it.</summary>
    public static void Start(Team club, int seasonWeeks)
    {
        var cost = Cost(club.WeeklyIncome, seasonWeeks, club.Stands);
        club.Budget -= cost;
        club.Ledger.Building += cost;
        club.StandWeeksLeft = WorksWeeks;
    }

    /// <summary>Why the club cannot start a stand now, or null if it can.</summary>
    public static string? WhyNot(int stands, int weeksLeft, decimal budget, decimal cost) =>
        weeksLeft > 0 ? $"Tribuna hələ tikilir: {weeksLeft} həftə qalıb."
        : stands >= MaxStands ? "Stadion artıq ən böyük ölçüdədir."
        : budget < cost ? "Büdcə tribunanın qiymətinə çatmır."
        : null;
}
