using System.Text.Json;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Finances;

/// <summary>
/// The managed club's budget at the end of each week of the year, for the
/// club page's chart. Kept on the season as JSON, one point a week, and
/// cleared when a new year begins. Each point names its club, so a manager
/// who changes jobs sees only his new club's weeks.
/// </summary>
public static class BudgetHistory
{
    public sealed record Point(int Week, decimal Budget, Guid TeamId);

    public static IReadOnlyList<Point> Read(Season season)
    {
        if (string.IsNullOrEmpty(season.BudgetHistoryJson))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<Point>>(season.BudgetHistoryJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>The club's points, oldest first.</summary>
    public static IReadOnlyList<Point> Of(Season season, Guid teamId) =>
        Read(season).Where(p => p.TeamId == teamId).OrderBy(p => p.Week).ToList();

    /// <summary>Notes the week's closing budget; a week noted twice keeps the later figure.</summary>
    public static void Record(Season season, Team club, int week)
    {
        var points = Read(season).Where(p => !(p.Week == week && p.TeamId == club.Id)).ToList();
        points.Add(new Point(week, club.Budget, club.Id));
        season.BudgetHistoryJson = JsonSerializer.Serialize(points.OrderBy(p => p.Week).ToList());
    }

    public static void Clear(Season season) => season.BudgetHistoryJson = null;
}
