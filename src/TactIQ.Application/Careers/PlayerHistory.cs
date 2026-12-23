using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Matches;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// Keeps every player's year at the rollover, before the matches it was read
/// from are cleared: one line for each club he played for, added up the way
/// his season page adds up the year being played.
/// </summary>
public static class PlayerHistory
{
    public static async Task CloseYearAsync(IAppDbContext db, Season season, IReadOnlyList<Team> clubs, CancellationToken ct)
    {
        var matches = await db.Matches
            .AsNoTracking()
            .Where(m => m.Competition.SeasonId == season.Id && m.IsPlayed && m.StatisticsJson != null)
            .ToListAsync(ct);

        db.PlayerSeasonLines.AddRange(Lines(season, matches, clubs));
    }

    /// <summary>
    /// The year's lines: one per player and club he played for, for players
    /// still in the save. A player gone from it has no page to show them on.
    /// </summary>
    public static IReadOnlyList<PlayerSeasonLine> Lines(Season season, IEnumerable<Match> matches, IReadOnlyList<Team> clubs)
    {
        var names = clubs.ToDictionary(c => c.Id, c => c.Name);
        var positions = clubs.SelectMany(c => c.Players).ToDictionary(p => p.Id, p => p.Position);

        var rows = new List<(Guid PlayerId, PlayerSeasonMatchDto Row)>();
        foreach (var match in matches)
        {
            if (!match.IsPlayed || MatchStatisticsStore.Read(match.StatisticsJson) is not { } stats)
                continue;

            var home = names.GetValueOrDefault(match.HomeTeamId, "");
            var away = names.GetValueOrDefault(match.AwayTeamId, "");
            foreach (var line in stats.Players.Where(p => p.Minutes > 0 && positions.ContainsKey(p.PlayerId)))
                rows.Add((line.PlayerId, PlayerSeasonService.Row(match, stats, line, "", home, away)));
        }

        return rows
            .GroupBy(r => (r.PlayerId, r.Row.TeamId))
            .Select(g =>
            {
                var t = PlayerSeasonService.Totals(g.Select(r => r.Row).ToList(), positions[g.Key.PlayerId]);
                return new PlayerSeasonLine
                {
                    Id = Guid.NewGuid(),
                    SeasonId = season.Id,
                    PlayerId = g.Key.PlayerId,
                    Year = season.Year,
                    TeamId = g.Key.TeamId,
                    TeamName = g.First().Row.TeamName,
                    Appearances = t.Appearances,
                    Starts = t.Starts,
                    Minutes = t.Minutes,
                    Goals = t.Goals,
                    Assists = t.Assists,
                    AverageRating = t.AverageRating,
                    YellowCards = t.YellowCards,
                    RedCards = t.RedCards,
                    PlayerOfTheMatch = t.PlayerOfTheMatch,
                    CleanSheets = t.CleanSheets,
                };
            })
            .ToList();
    }
}
