using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Careers;

/// <summary>One of the club's matches of the year, from its side.</summary>
public record YearResultDto(
    Guid MatchId, string CompetitionName, int Week, string OpponentName, bool Home, int GoalsFor, int GoalsAgainst);

/// <summary>A player of the manager's club over the year.</summary>
public record YearStarDto(Guid PlayerId, string Name, int Appearances, double? AverageRating, int Goals, int Assists);

/// <summary>
/// The manager's year at a glance, shown as the next begins: his club's record
/// in every competition, the best win and the worst defeat, the player of his
/// year and his top scorer, and the milestones he reached.
/// </summary>
public record YearReviewDto(
    string ClubName,
    int Played,
    int Won,
    int Drawn,
    int Lost,
    int GoalsFor,
    int GoalsAgainst,
    YearResultDto? BestWin,
    YearResultDto? WorstDefeat,
    YearStarDto? PlayerOfTheYear,
    YearStarDto? TopScorer,
    IReadOnlyList<AchievementDto> Achievements);

/// <summary>
/// Builds the review in two halves around the rollover: the results before it,
/// while the year's matches still exist, and the players after it, from the
/// season lines the rollover writes.
/// </summary>
public static class YearReview
{
    /// <summary>A player of the year must have played at least this share of the club's matches.</summary>
    public const double RegularShare = 0.4;

    /// <summary>And at least this many, so a short year still asks for a regular.</summary>
    public const int MinimumAppearances = 5;

    public sealed record Results(
        int Played, int Won, int Drawn, int Lost, int GoalsFor, int GoalsAgainst,
        YearResultDto? BestWin, YearResultDto? WorstDefeat);

    /// <summary>The club's played matches of the year, in every competition. Read before the rollover clears them.</summary>
    public static async Task<Results> ResultsAsync(IAppDbContext db, Guid seasonId, Guid clubId, CancellationToken ct)
    {
        var matches = await db.Matches.AsNoTracking()
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed
                        && (m.HomeTeamId == clubId || m.AwayTeamId == clubId))
            .ToListAsync(ct);

        return Summarise(matches, clubId);
    }

    public static Results Summarise(IReadOnlyList<Match> matches, Guid clubId)
    {
        var lines = matches.Select(m =>
        {
            var home = m.HomeTeamId == clubId;
            return new YearResultDto(
                m.Id,
                m.Competition?.Name ?? string.Empty,
                m.WeekNumber,
                home ? m.AwayTeam?.Name ?? string.Empty : m.HomeTeam?.Name ?? string.Empty,
                home,
                home ? m.HomeGoals : m.AwayGoals,
                home ? m.AwayGoals : m.HomeGoals);
        }).ToList();

        // The widest margin; between equal margins, the more goals, then away from home, then the latest.
        var best = lines.Where(l => l.GoalsFor > l.GoalsAgainst)
            .OrderByDescending(l => l.GoalsFor - l.GoalsAgainst)
            .ThenByDescending(l => l.GoalsFor)
            .ThenBy(l => l.Home)
            .ThenByDescending(l => l.Week)
            .FirstOrDefault();
        var worst = lines.Where(l => l.GoalsFor < l.GoalsAgainst)
            .OrderByDescending(l => l.GoalsAgainst - l.GoalsFor)
            .ThenByDescending(l => l.GoalsAgainst)
            .ThenByDescending(l => l.Home)
            .ThenByDescending(l => l.Week)
            .FirstOrDefault();

        return new Results(
            lines.Count,
            lines.Count(l => l.GoalsFor > l.GoalsAgainst),
            lines.Count(l => l.GoalsFor == l.GoalsAgainst),
            lines.Count(l => l.GoalsFor < l.GoalsAgainst),
            lines.Sum(l => l.GoalsFor),
            lines.Sum(l => l.GoalsAgainst),
            best,
            worst);
    }

    /// <summary>The player of the year and the top scorer, from the season lines the rollover has written.</summary>
    public static (YearStarDto? Player, YearStarDto? Scorer) Stars(
        IReadOnlyList<PlayerSeasonLine> lines, IReadOnlyDictionary<Guid, string> names, int clubMatches)
    {
        YearStarDto Star(PlayerSeasonLine l) => new(
            l.PlayerId, names.TryGetValue(l.PlayerId, out var n) ? n : "?", l.Appearances,
            l.AverageRating is { } r ? Math.Round(r, 2) : null, l.Goals, l.Assists);

        var regular = Math.Max(MinimumAppearances, (int)Math.Ceiling(clubMatches * RegularShare));
        var player = lines
            .Where(l => l.AverageRating is not null && l.Appearances >= regular)
            .OrderByDescending(l => l.AverageRating)
            .ThenByDescending(l => l.Appearances)
            .FirstOrDefault();
        var scorer = lines
            .Where(l => l.Goals > 0)
            .OrderByDescending(l => l.Goals)
            .ThenByDescending(l => l.Assists)
            .ThenBy(l => l.Appearances)
            .FirstOrDefault();

        return (player is null ? null : Star(player), scorer is null ? null : Star(scorer));
    }

    /// <summary>
    /// The milestones of the year just closed: those earned during it, and
    /// those its closing awarded (a promotion is counted at the rollover, when
    /// the season is already the next one).
    /// </summary>
    public static IReadOnlyList<AchievementDto> Earned(Season season, int closedYear) =>
        Achievements.Read(season)
            .Where(e => e.Year == closedYear || (e.Year == season.Year && e.Week == 0))
            .Select(e => new AchievementDto(e.Kind.ToString(), Achievements.Title(e.Kind), Achievements.Description(e.Kind), e.Year))
            .ToList();
}
