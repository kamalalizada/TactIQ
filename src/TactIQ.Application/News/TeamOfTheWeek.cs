using TactIQ.Application.Careers;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.News;

/// <summary>
/// The best eleven of one league round, by match rating: a 4-3-3, each line
/// by the player's own position, as the team of the season is picked.
/// </summary>
public static class TeamOfTheWeek
{
    /// <summary>The fewest minutes a player must have played in the round to be picked.</summary>
    public const int MinimumMinutes = 60;

    public sealed record Pick(Guid PlayerId, string Name, Guid TeamId, Position Position, double Rating);

    /// <summary>
    /// The round's eleven from its matches' stat lines. A line short of
    /// players who played long enough is left short, not filled out of position.
    /// </summary>
    public static IReadOnlyList<Pick> Of(IEnumerable<Match> matches, IReadOnlyDictionary<Guid, Player> players)
    {
        var lines = matches
            .Select(m => MatchStatisticsStore.Read(m.StatisticsJson))
            .Where(s => s is not null)
            .SelectMany(s => s!.Players)
            .Where(l => l.Rating is not null && l.Minutes >= MinimumMinutes && players.ContainsKey(l.PlayerId))
            .OrderByDescending(l => l.Rating)
            .ThenByDescending(l => l.Goals + l.Assists)
            .ThenByDescending(l => l.Minutes)
            .ThenBy(l => players[l.PlayerId].Name, StringComparer.Ordinal)
            .ToList();

        return SeasonAwards.Shape
            .SelectMany(line => lines
                .Where(l => players[l.PlayerId].Position == line.Position)
                .Take(line.Count)
                .Select(l => new Pick(l.PlayerId, players[l.PlayerId].Name, l.TeamId, line.Position, l.Rating!.Value)))
            .ToList();
    }

    /// <summary>"Raya; Saliba, Gabriel, Hakimi, Cancelo; Rice, Pedri, Odegaard; Salah, Haaland, Saka."</summary>
    public static string Lineup(IReadOnlyList<Pick> eleven) =>
        string.Join("; ", SeasonAwards.Shape
            .Select(line => string.Join(", ", eleven.Where(p => p.Position == line.Position).Select(p => p.Name)))
            .Where(names => names.Length > 0)) + ".";
}
