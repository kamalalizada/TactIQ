using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Europe;

/// <summary>
/// Where European football sits in the season week and across the season.
///
/// A season week has seven days. The Champions League takes days 2 and 3,
/// the Europa and Conference leagues day 4, and the league round is day 6.
/// European weeks are fixed against the length of the longest league, so a
/// final always falls in the season's last week.
/// </summary>
public static class SeasonCalendar
{
    public const int LeagueDay = 6;

    /// <summary>
    /// Weeks after the leagues for the promotion play-offs: semi-finals, then
    /// the final. Only a season with a second division has them.
    /// </summary>
    public const int PlayoffWeeks = 2;

    /// <summary>The weeks the leagues are played in: the longest league's rounds.</summary>
    public static int LeagueWeeks(IEnumerable<Competition> leagues) =>
        leagues.Where(c => c.Kind == CompetitionKind.League)
            .Select(c => 2 * (c.TeamCount - 1)).DefaultIfEmpty(0).Max();

    /// <summary>
    /// The season's length: the leagues' weeks, and two more for the play-offs
    /// where there is a second division. Europe's final is in its last week.
    /// </summary>
    public static int Length(IEnumerable<Competition> leagues)
    {
        var list = leagues.Where(c => c.Kind == CompetitionKind.League).ToList();
        return LeagueWeeks(list) + (list.Any(c => c.Division > 1) ? PlayoffWeeks : 0);
    }

    /// <summary>
    /// The save's season length, read from its leagues. Everything measured
    /// against the season (the transfer windows, the board's halves, the
    /// stands) reads it here, so the manager and the computer clubs never
    /// count the year differently.
    /// </summary>
    public static async Task<int> LengthAsync(IAppDbContext db, Guid seasonId, CancellationToken ct) =>
        Length(await db.Competitions
            .AsNoTracking()
            .Where(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.League)
            .ToListAsync(ct));

    /// <summary>The most league-phase matches any competition plays.</summary>
    public const int MaxMatchdays = 8;

    /// <summary>European nights, in the order they are played.</summary>
    public static readonly IReadOnlyList<int> EuropeDays = [2, 3, 4];

    private static readonly IReadOnlyList<int> ChampionsLeagueDays = [2, 3];
    private static readonly IReadOnlyList<int> SecondTierDays = [4];

    public static IReadOnlyList<int> DaysOf(CompetitionKind kind) =>
        kind == CompetitionKind.ChampionsLeague ? ChampionsLeagueDays : SecondTierDays;

    /// <summary>
    /// Days that pass between the previous playing slot and this one. The
    /// slots are days 2, 3, 4 and 6; day 2 follows last week's day 6.
    /// </summary>
    public static int RestDaysBefore(int day) => day switch
    {
        2 => 3,
        3 => 1,
        4 => 1,
        LeagueDay => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(day), day, "Not a playing day.")
    };

    /// <summary>League-phase matchdays fall on alternate weeks from week 3.</summary>
    public static int LeaguePhaseWeek(int matchday)
    {
        if (matchday < 1 || matchday > MaxMatchdays)
            throw new ArgumentOutOfRangeException(nameof(matchday));

        return 2 * matchday + 1;
    }

    /// <summary>The weeks a knockout round's legs are played in; the final has one.</summary>
    public static (int FirstLeg, int? SecondLeg) KnockoutWeeks(CupRound round, int seasonLength) => round switch
    {
        CupRound.KnockoutPlayoff => (seasonLength - 16, seasonLength - 15),
        CupRound.RoundOf16 => (seasonLength - 12, seasonLength - 11),
        CupRound.QuarterFinal => (seasonLength - 8, seasonLength - 7),
        CupRound.SemiFinal => (seasonLength - 4, seasonLength - 3),
        CupRound.Final => (seasonLength, null),
        _ => throw new ArgumentOutOfRangeException(nameof(round), round, "Not a European knockout round.")
    };
}
