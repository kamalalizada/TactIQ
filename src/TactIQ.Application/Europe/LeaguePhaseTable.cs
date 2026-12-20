using TactIQ.Domain.Entities;

namespace TactIQ.Application.Europe;

public record PhaseRow(
    int Rank, Guid TeamId, int Played, int Won, int Drawn, int Lost, int GoalsFor, int GoalsAgainst, int Points)
{
    public int GoalDifference => GoalsFor - GoalsAgainst;
}

/// <summary>
/// The one table every club in a league phase shares. It is worked out from
/// the matches each time rather than stored, so it cannot drift from them.
/// </summary>
public static class LeaguePhaseTable
{
    public static IReadOnlyList<PhaseRow> Build(
        IReadOnlyList<Guid> entrants,
        IEnumerable<Match> leaguePhaseMatches,
        IReadOnlyDictionary<Guid, double> strength)
    {
        var rows = entrants.ToDictionary(id => id, id => new Tally());

        foreach (var match in leaguePhaseMatches.Where(m => m.IsPlayed))
        {
            if (rows.TryGetValue(match.HomeTeamId, out var home))
                home.Add(match.HomeGoals, match.AwayGoals);

            if (rows.TryGetValue(match.AwayTeamId, out var away))
                away.Add(match.AwayGoals, match.HomeGoals);
        }

        return rows
            .OrderByDescending(r => r.Value.Points)
            .ThenByDescending(r => r.Value.GoalsFor - r.Value.GoalsAgainst)
            .ThenByDescending(r => r.Value.GoalsFor)
            .ThenByDescending(r => r.Value.Won)
            .ThenByDescending(r => strength.GetValueOrDefault(r.Key))
            .ThenBy(r => r.Key)
            .Select((r, i) => new PhaseRow(
                i + 1, r.Key, r.Value.Played, r.Value.Won, r.Value.Drawn, r.Value.Lost,
                r.Value.GoalsFor, r.Value.GoalsAgainst, r.Value.Points))
            .ToList();
    }

    private sealed class Tally
    {
        public int Played, Won, Drawn, Lost, GoalsFor, GoalsAgainst;

        public int Points => Won * 3 + Drawn;

        public void Add(int scored, int conceded)
        {
            Played++;
            GoalsFor += scored;
            GoalsAgainst += conceded;

            if (scored > conceded) Won++;
            else if (scored == conceded) Drawn++;
            else Lost++;
        }
    }
}
