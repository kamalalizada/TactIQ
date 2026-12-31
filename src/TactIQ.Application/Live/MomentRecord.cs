using TactIQ.Application.Simulation;

namespace TactIQ.Application.Live;

/// <summary>One match's decisive moments, for the manager's season record.</summary>
public sealed record MomentMatchDto(
    Guid MatchId,
    int Week,
    string Opponent,
    bool Home,
    int Taken,
    int Scored,
    int Faced,
    int Saved);

/// <summary>
/// The manager's decisive moments over a season (docs/decisions.md, Q33): how
/// many strikes he took and scored, how many kicks against him he faced and
/// kept out, and the share of each.
/// </summary>
public sealed record MomentRecordDto(
    int Matches,
    int Taken,
    int Scored,
    int Faced,
    int Saved,
    double? ScoredShare,
    double? SavedShare,
    IReadOnlyList<MomentMatchDto> ByMatch);

/// <summary>A played match of the manager's club with what its record kept.</summary>
public sealed record MomentSource(
    Guid MatchId,
    int Week,
    int Day,
    Guid HomeTeamId,
    string HomeName,
    string AwayName,
    string? StatisticsJson);

public static class MomentRecord
{
    /// <summary>The season's record for one club, from its played matches.</summary>
    public static MomentRecordDto Of(Guid clubId, IEnumerable<MomentSource> matches)
    {
        var rows = matches
            .Select(m => (Match: m, Tally: MatchStatisticsStore.Read(m.StatisticsJson)?.Moments))
            .Where(x => x.Tally is { } t && t.TeamId == clubId && t.Taken + t.Faced > 0)
            .OrderBy(x => x.Match.Week)
            .ThenBy(x => x.Match.Day)
            .Select(x =>
            {
                var home = x.Match.HomeTeamId == clubId;
                var t = x.Tally!;
                return new MomentMatchDto(
                    x.Match.MatchId, x.Match.Week, home ? x.Match.AwayName : x.Match.HomeName, home,
                    t.Taken, t.Scored, t.Faced, t.Saved);
            })
            .ToList();

        var taken = rows.Sum(r => r.Taken);
        var scored = rows.Sum(r => r.Scored);
        var faced = rows.Sum(r => r.Faced);
        var saved = rows.Sum(r => r.Saved);

        return new MomentRecordDto(
            rows.Count,
            taken,
            scored,
            faced,
            saved,
            taken == 0 ? null : Math.Round(scored / (double)taken, 3),
            faced == 0 ? null : Math.Round(saved / (double)faced, 3),
            rows);
    }
}
