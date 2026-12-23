using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// The league's awards for a season: the best average match rating, and the
/// same among the young. Read from the ratings the matches kept.
/// </summary>
public static class SeasonAwards
{
    /// <summary>The oldest a player can be, at the season's end, to be its best young player.</summary>
    public const int YoungMaxAge = 21;

    /// <summary>The share of the league's rounds a player must be rated in to be considered.</summary>
    public const double ShareOfRounds = 0.5;

    public sealed record Winner(Guid PlayerId, string Name, string TeamName, double Rating, int Matches);

    public sealed record Result(Winner? Best, Winner? Young, IReadOnlyList<Selected>? Eleven = null);

    /// <summary>One of the season's eleven, in the line he was picked for.</summary>
    public sealed record Selected(Winner Player, Position Position);

    /// <summary>The team of the season's shape: a 4-3-3, the line by the player's own position.</summary>
    public static readonly IReadOnlyList<(Position Position, int Count)> Shape =
        [(Position.GK, 1), (Position.DEF, 4), (Position.MID, 3), (Position.FWD, 3)];

    public static Result Pick(IEnumerable<Match> matches, IReadOnlyList<Team> clubs, int rounds)
    {
        var where = clubs
            .SelectMany(c => c.Players.Select(p => (Player: p, Club: c)))
            .ToDictionary(x => x.Player.Id);

        var tallies = new Dictionary<Guid, (double Sum, int Count)>();
        // The club he played these matches for, which a player sold since no
        // longer is: the one he was rated for most often.
        var playedFor = new Dictionary<Guid, Dictionary<Guid, int>>();
        var clubNames = clubs.ToDictionary(c => c.Id, c => c.Name);

        foreach (var match in matches)
        {
            if (MatchStatisticsStore.Read(match.StatisticsJson) is not { } stats)
                continue;

            foreach (var line in stats.Players)
            {
                if (line.Rating is not { } rating)
                    continue;

                var (sum, count) = tallies.GetValueOrDefault(line.PlayerId);
                tallies[line.PlayerId] = (sum + rating, count + 1);

                if (!playedFor.TryGetValue(line.PlayerId, out var teams))
                    playedFor[line.PlayerId] = teams = [];
                teams[line.TeamId] = teams.GetValueOrDefault(line.TeamId) + 1;
            }
        }

        var enough = Math.Max(1, (int)Math.Ceiling(rounds * ShareOfRounds));

        var candidates = tallies
            .Where(t => t.Value.Count >= enough && where.ContainsKey(t.Key))
            .Select(t =>
            {
                var (player, club) = where[t.Key];
                var team = playedFor[t.Key].OrderByDescending(x => x.Value).First().Key;
                return (Player: player, Winner: new Winner(
                    player.Id, player.Name, clubNames.GetValueOrDefault(team, club.Name),
                    Math.Round(t.Value.Sum / t.Value.Count, 2), t.Value.Count));
            })
            .OrderByDescending(c => c.Winner.Rating)
            .ThenByDescending(c => c.Winner.Matches)
            .ThenBy(c => c.Winner.Name, StringComparer.Ordinal)
            .ToList();

        // A line short of rated players is left short rather than filled out of position.
        var eleven = Shape
            .SelectMany(line => candidates
                .Where(c => c.Player.Position == line.Position)
                .Take(line.Count)
                .Select(c => new Selected(c.Winner, line.Position)))
            .ToList();

        return new Result(
            candidates.Select(c => c.Winner).FirstOrDefault(),
            candidates.Where(c => c.Player.Age <= YoungMaxAge).Select(c => c.Winner).FirstOrDefault(),
            eleven);
    }
}
