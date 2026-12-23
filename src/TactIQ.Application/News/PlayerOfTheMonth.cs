using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.News;

/// <summary>
/// The best player of a league over a month of four season weeks, by
/// average match rating among those who played in nearly every round of it.
/// </summary>
public static class PlayerOfTheMonth
{
    /// <summary>Season weeks in a month: the award is given in weeks 4, 8, 12…</summary>
    public const int WeeksPerMonth = 4;

    /// <summary>What the award does for the winner's spirits.</summary>
    public const int MoraleLift = 6;

    public sealed record Winner(Guid PlayerId, Guid TeamId, int Appearances, double AverageRating, int Goals, int Assists);

    public static bool IsAwardWeek(int week) => week > 0 && week % WeeksPerMonth == 0;

    /// <summary>The month's number in the year: week 4 ends the first.</summary>
    public static int MonthOf(int week) => week / WeeksPerMonth;

    /// <summary>
    /// The month's best from its league matches. A player must have played
    /// in every round but one, and in two at the least; ties go to more goals
    /// and assists, then more appearances, then the lower id so the pick is fixed.
    /// </summary>
    public static Winner? Pick(IReadOnlyList<Match> matches)
    {
        var rounds = matches.Select(m => m.WeekNumber).Distinct().Count();
        var needed = Math.Max(2, rounds - 1);

        return matches
            .Select(m => MatchStatisticsStore.Read(m.StatisticsJson))
            .Where(s => s is not null)
            .SelectMany(s => s!.Players)
            .Where(l => l.Minutes > 0 && l.Rating is not null)
            .GroupBy(l => (l.PlayerId, l.TeamId))
            .Where(g => g.Count() >= needed)
            .Select(g => new Winner(g.Key.PlayerId, g.Key.TeamId, g.Count(),
                g.Average(l => l.Rating!.Value), g.Sum(l => l.Goals), g.Sum(l => l.Assists)))
            .OrderByDescending(w => w.AverageRating)
            .ThenByDescending(w => w.Goals + w.Assists)
            .ThenByDescending(w => w.Appearances)
            .ThenBy(w => w.PlayerId)
            .FirstOrDefault();
    }
}
