using TactIQ.Domain.Entities;

namespace TactIQ.Application.Scheduling;

/// <summary>
/// Spreads a league's rounds across the season. The longest league plays
/// every week; a shorter one keeps its first round in week one and its last
/// in the season's last week, with its free weeks spread evenly between, as
/// international breaks fall. A match's <c>WeekNumber</c> is then the season
/// week for every competition alike, and the league's <c>CurrentWeek</c>
/// counts its rounds.
/// </summary>
public static class LeagueCalendar
{
    /// <summary>The season week a league's round is played in.</summary>
    public static int WeekOf(int round, int rounds, int seasonLength)
    {
        if (rounds <= 1 || seasonLength <= rounds)
            return round;

        return 1 + (int)Math.Round((round - 1) * (double)(seasonLength - 1) / (rounds - 1),
            MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Moves freshly drawn fixtures, numbered by round, onto their season
    /// weeks.
    /// </summary>
    public static void Spread(IEnumerable<Match> matches, int rounds, int seasonLength)
    {
        foreach (var match in matches)
            match.WeekNumber = WeekOf(match.WeekNumber, rounds, seasonLength);
    }

    /// <summary>
    /// The season week of a league's round, read from its own fixtures so it
    /// holds for a save drawn before rounds were spread, where the two are
    /// the same. A round past the last is its own number.
    /// </summary>
    public static int WeekOfRound(IReadOnlyList<int> fixtureWeeks, int round)
    {
        var weeks = fixtureWeeks.Distinct().Order().ToList();
        return round >= 1 && round <= weeks.Count ? weeks[round - 1] : round;
    }
}
