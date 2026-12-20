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
