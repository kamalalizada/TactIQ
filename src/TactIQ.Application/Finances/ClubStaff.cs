using TactIQ.Domain.Entities;

namespace TactIQ.Application.Finances;

/// <summary>The three posts of a club's backroom staff. Not stored as a kind: each is a column on the club.</summary>
public enum StaffRole
{
    Fitness = 0,
    Medical = 1,
    Youth = 2
}

/// <summary>
/// A club's backroom: a fitness coach, a physio and a youth coach, each
/// ordinary, good or excellent. Better staff cost a share of the club's
/// weekly income, so a post costs a small club what it costs a large one
/// in proportion. A fitness coach brings condition back faster, a physio
/// shortens injuries, and a youth coach adds a point to some of the young
/// players' growth over the summer.
/// </summary>
public static class ClubStaff
{
    public const int Ordinary = 1;
    public const int Excellent = 3;

    /// <summary>Up to this age, after the summer's birthday, a youth coach's work shows.</summary>
    public const int YouthAge = 21;

    public static readonly IReadOnlyList<StaffRole> Roles = [StaffRole.Fitness, StaffRole.Medical, StaffRole.Youth];

    /// <summary>A post's weekly cost: nothing for ordinary staff, 1.5% and 4% of the weekly income above it.</summary>
    public static decimal WeeklyCost(Team club, int level) => level switch
    {
        2 => Math.Round(club.WeeklyIncome * 0.015m),
        >= Excellent => Math.Round(club.WeeklyIncome * 0.04m),
        _ => 0m
    };

    public static decimal WeeklyBill(Team club) =>
        Roles.Sum(role => WeeklyCost(club, LevelOf(club, role)));

    /// <summary>
    /// What a better youth coach costs at once: his extra wage for the weeks
    /// of the season already gone. His work is read once, at the summer, so a
    /// coach hired in the last week would otherwise bring a whole year's
    /// growth for a week's pay. Fitness and medical staff work week by week
    /// and are paid only from the week they start.
    /// </summary>
    public static decimal BackPay(Team club, StaffRole role, int from, int to, int weeksGone) =>
        role == StaffRole.Youth && to > from && weeksGone > 0
            ? (WeeklyCost(club, to) - WeeklyCost(club, from)) * weeksGone
            : 0m;

    /// <summary>The share of missing condition a day's rest gives back.</summary>
    public static double RecoveryPerDay(int fitnessLevel) =>
        Simulation.EngineConstants.ConditionRecoveryPerDay + 0.02 * (Math.Clamp(fitnessLevel, Ordinary, Excellent) - Ordinary);

    /// <summary>An injury's weeks out under this physio: 15% shorter a level, never under a week.</summary>
    public static int InjuryWeeks(int weeks, int medicalLevel) =>
        Math.Max(1, (int)Math.Round(weeks * (1 - 0.15 * (Math.Clamp(medicalLevel, Ordinary, Excellent) - Ordinary)),
            MidpointRounding.AwayFromZero));

    /// <summary>The chance a young player gains an extra point over the summer.</summary>
    public static double YouthBoostChance(int youthLevel) => youthLevel switch
    {
        2 => 0.35,
        >= Excellent => 0.7,
        _ => 0.0
    };

    public static int LevelOf(Team club, StaffRole role) => role switch
    {
        StaffRole.Fitness => club.FitnessStaff,
        StaffRole.Medical => club.MedicalStaff,
        _ => club.YouthStaff
    };

    public static void Set(Team club, StaffRole role, int level)
    {
        level = Math.Clamp(level, Ordinary, Excellent);
        switch (role)
        {
            case StaffRole.Fitness: club.FitnessStaff = level; break;
            case StaffRole.Medical: club.MedicalStaff = level; break;
            default: club.YouthStaff = level; break;
        }
    }

    /// <summary>Weeks of income in the bank below which a computer club hires no better than ordinary.</summary>
    public const int TightWeeks = 20;

    /// <summary>Weeks of income in the bank from which a computer club counts itself rich.</summary>
    public const int RichWeeks = 50;

    /// <summary>
    /// A computer club's staff for the year, by its ambition and its money.
    /// A club in debt or with under <see cref="TightWeeks"/> weeks of income
    /// in the bank keeps ordinary staff. Above that, a club in the top third
    /// of its league by expected finish hires good staff, and excellent if it
    /// is also rich (<see cref="RichWeeks"/> weeks or more); a rich club
    /// lower down hires good staff too.
    /// </summary>
    public static void SetForComputer(Team club, int expectedFinish, int leagueSize)
    {
        var weeks = club.WeeklyIncome > 0 ? club.Budget / club.WeeklyIncome : 0m;
        var ambitious = expectedFinish <= Math.Ceiling(leagueSize / 3.0);
        var level = weeks < TightWeeks ? Ordinary
            : ambitious && weeks >= RichWeeks ? Excellent
            : ambitious || weeks >= RichWeeks ? 2
            : Ordinary;
        foreach (var role in Roles)
            Set(club, role, level);
    }

    public static string Title(StaffRole role) => role switch
    {
        StaffRole.Fitness => "Fitnes məşqçisi",
        StaffRole.Medical => "Fizioterapevt",
        _ => "Gənclər məşqçisi"
    };

    public static string LevelName(int level) => level switch
    {
        2 => "Yaxşı",
        >= Excellent => "Əla",
        _ => "Adi"
    };

    /// <summary>What the post does at this level, in a line.</summary>
    public static string Effect(StaffRole role, int level) => (role, Math.Clamp(level, Ordinary, Excellent)) switch
    {
        (StaffRole.Fitness, 1) => "Oyunçular gündə çatışmayan kondisiyanın 18%-ni bərpa edir.",
        (StaffRole.Fitness, 2) => "Gündəlik bərpa 20%-ə qalxır.",
        (StaffRole.Fitness, _) => "Gündəlik bərpa 22%-ə qalxır.",
        (StaffRole.Medical, 1) => "Zədələr adi müddətdə sağalır.",
        (StaffRole.Medical, 2) => "Zədələr 15% tez sağalır.",
        (StaffRole.Medical, _) => "Zədələr 30% tez sağalır.",
        (StaffRole.Youth, 1) => "Gənclər adi qaydada inkişaf edir.",
        (StaffRole.Youth, 2) => "21 yaşadək oyunçuların 35%-i yayda əlavə 1 xal qazanır.",
        _ => "21 yaşadək oyunçuların 70%-i yayda əlavə 1 xal qazanır."
    };
}
