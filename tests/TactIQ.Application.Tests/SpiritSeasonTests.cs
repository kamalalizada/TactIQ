using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using Xunit.Abstractions;

namespace TactIQ.Application.Tests;

/// <summary>
/// Form and morale feed on results, and results on them. Over a season with
/// the real squads that loop must not run away: the table may stretch a
/// little, but the strongest side must not walk the league because it won
/// early, nor the bottom side sink without trace.
/// </summary>
public class SpiritSeasonTests(ITestOutputHelper output)
{
    private static (List<(double Strength, int Points)> Table, List<Player> Players) Season(bool carrySpirit)
    {
        var teams = new TeamFactory(new Random(21)).CreateLeagueTeams(Guid.NewGuid(), "England");
        var engine = new MatchEngine(new Random(21));
        var points = teams.ToDictionary(t => t.Id, _ => 0);

        // A double round robin, a round at a time, so form builds as it would.
        var fixtures = new List<List<(Team Home, Team Away)>>();
        for (var leg = 0; leg < 2; leg++)
            for (var round = 0; round < teams.Count - 1; round++)
                fixtures.Add(RoundRobin(teams, round, leg == 1));

        foreach (var round in fixtures)
        {
            foreach (var (home, away) in round)
            {
                var result = engine.SimulateInstant(home, away);
                points[home.Id] += Points(result.HomeGoals, result.AwayGoals);
                points[away.Id] += Points(result.AwayGoals, result.HomeGoals);

                if (!carrySpirit)
                    continue;

                var match = new Match { HomeTeam = home, AwayTeam = away, HomeGoals = result.HomeGoals, AwayGoals = result.AwayGoals };
                SquadAftermath.Apply(match, result.Aftermath);

                // Only form and morale are under test: everyone is fit again.
                foreach (var p in home.Players.Concat(away.Players))
                {
                    p.Condition = 100;
                    p.MatchesInjured = 0;
                    p.MatchesSuspended = 0;
                }
            }

            if (carrySpirit)
                SquadAftermath.TickWeek(teams.SelectMany(t => t.Players));
        }

        var table = teams
            .Select(t => (Strength: t.Players.Where(p => p.IsStarter).Average(p => (double)p.Overall), Points: points[t.Id]))
            .OrderByDescending(x => x.Points)
            .ToList();
        return (table, teams.SelectMany(t => t.Players).ToList());
    }

    private static List<(Team, Team)> RoundRobin(List<Team> teams, int round, bool reverse)
    {
        var n = teams.Count;
        var order = new List<Team> { teams[0] };
        for (var i = 0; i < n - 1; i++)
            order.Add(teams[1 + (i + round) % (n - 1)]);

        var pairs = new List<(Team, Team)>();
        for (var i = 0; i < n / 2; i++)
        {
            var (a, b) = (order[i], order[n - 1 - i]);
            pairs.Add(reverse ? (b, a) : (a, b));
        }
        return pairs;
    }

    private static int Points(int f, int a) => f > a ? 3 : f == a ? 1 : 0;

    [Fact]
    public void FormAndMoraleDoNotRunAwayOverASeason()
    {
        var (plain, _) = Season(carrySpirit: false);
        var (carried, players) = Season(carrySpirit: true);

        var morale = players.Select(p => (double)p.Morale).ToList();
        var form = players.Where(p => p.Form != PlayerSpirit.NeutralForm).Select(p => p.Form).ToList();

        output.WriteLine($"plain   top {plain[0].Points} bottom {plain[^1].Points}");
        output.WriteLine($"carried top {carried[0].Points} bottom {carried[^1].Points}");
        output.WriteLine($"morale avg {morale.Average():F1} min {morale.Min()} max {morale.Max()} " +
                         $"below 40 {morale.Count(m => m < 40)} above 90 {morale.Count(m => m > 90)} of {morale.Count}");
        output.WriteLine($"form avg {form.Average():F2} min {form.Min():F2} max {form.Max():F2}");

        // The champion's haul and the bottom side's stay in a real league's range.
        Assert.InRange(carried[0].Points, 70, 100);
        Assert.InRange(carried[^1].Points, 15, 45);
        // Morale spreads, but the squad as a whole stays near content.
        Assert.InRange(morale.Average(), 55, 75);
        Assert.InRange(form.Average(), 6.2, 7.0);
    }
}
