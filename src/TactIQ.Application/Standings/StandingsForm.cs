using TactIQ.Domain.Entities;

namespace TactIQ.Application.Standings;

/// <summary>
/// A club's last few results in one competition, as a table prints them
/// beside the points: W, D or L, oldest first, latest last.
/// </summary>
public static class StandingsForm
{
    public const int Length = 5;

    public static string Of(Guid teamId, IEnumerable<Match> matches, int length = Length) =>
        string.Concat(matches
            .Where(m => m.IsPlayed && (m.HomeTeamId == teamId || m.AwayTeamId == teamId))
            .OrderByDescending(m => m.WeekNumber).ThenByDescending(m => m.Day)
            .Take(length)
            .Reverse()
            .Select(m =>
            {
                var (own, other) = m.HomeTeamId == teamId ? (m.HomeGoals, m.AwayGoals) : (m.AwayGoals, m.HomeGoals);
                return own > other ? 'W' : own == other ? 'D' : 'L';
            }));
}
