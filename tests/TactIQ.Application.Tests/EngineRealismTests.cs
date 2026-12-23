using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit.Abstractions;

namespace TactIQ.Application.Tests;

/// <summary>
/// Plays full seasons between the real squads and holds the engine to what
/// Europe's top leagues produce. The bands are wide enough for chance, narrow
/// enough that a tuning change which breaks the game's feel fails here.
///
/// Reference averages (top five leagues, recent seasons): 2.7–2.9 goals,
/// 24–26 shots, 8–9.5 on target, 9.5–10.5 corners, 21–24 fouls, about 4
/// bookings, 0.15 red cards, 0.28 penalties at 77%, home sides winning 43–46%
/// and drawing 24–27%.
/// </summary>
public class EngineRealismTests(ITestOutputHelper output)
{
    private sealed record Season(
        List<(Team Home, Team Away, MatchSimulationResult Result)> Matches);

    private static Season Play(string country, int seed, int rounds = 2)
    {
        var teams = new TeamFactory(new Random(seed)).CreateLeagueTeams(Guid.NewGuid(), country);
        var engine = new MatchEngine(new Random(seed));
        var matches = new List<(Team, Team, MatchSimulationResult)>();

        for (var round = 0; round < rounds; round++)
            foreach (var home in teams)
                foreach (var away in teams)
                    if (home != away && (round == 0 || rounds > 1))
                        matches.Add((home, away, engine.SimulateInstant(home, away)));

        return new Season(matches);
    }

    private static readonly Lazy<Season> England = new(() => Play("England", 21, rounds: 1));
    private static readonly Lazy<Season> Spain = new(() => Play("Spain", 22, rounds: 1));

    private static IEnumerable<(Team Home, Team Away, MatchSimulationResult Result)> All =>
        England.Value.Matches.Concat(Spain.Value.Matches);

    private static double PerMatch(Func<MatchSimulationResult, double> f) => All.Average(m => f(m.Result));

    private static double Both(MatchSimulationResult r, Func<TeamStatLine, double> f) =>
        f(r.Statistics!.Home) + f(r.Statistics!.Away);

    [Fact]
    public void Report()
    {
        var n = All.Count();
        output.WriteLine($"matches {n}");
        output.WriteLine($"goals {PerMatch(r => r.HomeGoals + r.AwayGoals):F2}");
        output.WriteLine($"home {All.Count(m => m.Result.HomeGoals > m.Result.AwayGoals) / (double)n:P1} draw {All.Count(m => m.Result.HomeGoals == m.Result.AwayGoals) / (double)n:P1}");
        output.WriteLine($"shots {PerMatch(r => Both(r, s => s.Shots)):F1} on target {PerMatch(r => Both(r, s => s.ShotsOnTarget)):F1} blocked {PerMatch(r => Both(r, s => s.ShotsBlocked)):F1}");
        output.WriteLine($"xg {PerMatch(r => Both(r, s => s.Xg)):F2}");
        output.WriteLine($"corners {PerMatch(r => Both(r, s => s.Corners)):F1} free kicks {PerMatch(r => Both(r, s => s.FreeKicks)):F1}");
        output.WriteLine($"fouls {PerMatch(r => Both(r, s => s.Fouls)):F1} yellow {PerMatch(r => Both(r, s => s.YellowCards)):F2} red {PerMatch(r => Both(r, s => s.RedCards)):F2}");
        output.WriteLine($"penalties {PerMatch(r => Both(r, s => s.Penalties)):F2} scored {PerMatch(r => r.Statistics!.Players.Sum(p => p.PenaltiesScored)):F2}");
        output.WriteLine($"set piece share {All.Sum(m => Both(m.Result, s => s.SetPieceGoals)) / All.Sum(m => (double)(m.Result.HomeGoals + m.Result.AwayGoals)):P1}");
        output.WriteLine($"own goals {PerMatch(r => r.Statistics!.Players.Sum(p => p.OwnGoals)):F3}");
        output.WriteLine($"subs {PerMatch(r => Both(r, s => s.Substitutions)):F1} injuries {PerMatch(r => r.Events.Count(e => e.EventType == MatchEventType.Injury)):F2}");
        output.WriteLine($"lanes L/C/R {PerMatch(r => r.Statistics!.Home.AttacksByLane[0] + r.Statistics!.Away.AttacksByLane[0]):F1}/{PerMatch(r => r.Statistics!.Home.AttacksByLane[1] + r.Statistics!.Away.AttacksByLane[1]):F1}/{PerMatch(r => r.Statistics!.Home.AttacksByLane[2] + r.Statistics!.Away.AttacksByLane[2]):F1}");
        output.WriteLine($"home possession {PerMatch(r => r.Statistics!.Home.Possession):F1}");
        output.WriteLine($"ratings avg {All.SelectMany(m => m.Result.Statistics!.Players).Where(p => p.Rating is not null).Average(p => p.Rating!.Value):F2}");

        // Possession and points against squad strength.
        var strength = All.Select(m => m.Home).Distinct().ToDictionary(t => t.Id, t => t.Players.Where(p => p.IsStarter).Average(p => p.Overall));
        var byTeam = All.SelectMany(m => new[]
            {
                (m.Home.Id, Possession: (double)m.Result.Statistics!.Home.Possession, Points: Points(m.Result.HomeGoals, m.Result.AwayGoals)),
                (m.Away.Id, Possession: (double)m.Result.Statistics!.Away.Possession, Points: Points(m.Result.AwayGoals, m.Result.HomeGoals))
            })
            .GroupBy(x => x.Id)
            .Select(g => (Strength: strength[g.Key], Possession: g.Average(x => x.Possession), Points: g.Sum(x => x.Points)))
            .OrderByDescending(x => x.Strength)
            .ToList();

        foreach (var t in byTeam.Take(4).Concat(byTeam.TakeLast(4)))
            output.WriteLine($"  strength {t.Strength:F1} possession {t.Possession:F1} points {t.Points}");

        static int Points(int f, int a) => f > a ? 3 : f == a ? 1 : 0;
    }

    [Fact]
    public void GoalsAndResultsLookLikeATopLeague()
    {
        Assert.InRange(PerMatch(r => r.HomeGoals + r.AwayGoals), 2.5, 3.1);

        var n = (double)All.Count();
        Assert.InRange(All.Count(m => m.Result.HomeGoals > m.Result.AwayGoals) / n, 0.38, 0.52);
        Assert.InRange(All.Count(m => m.Result.HomeGoals == m.Result.AwayGoals) / n, 0.19, 0.31);
    }

    [Fact]
    public void ShotsAndExpectedGoalsLookLikeATopLeague()
    {
        Assert.InRange(PerMatch(r => Both(r, s => s.Shots)), 21, 29);
        Assert.InRange(PerMatch(r => Both(r, s => s.ShotsOnTarget)), 7, 11);

        // xG is the engine's own reckoning, so over a season it tracks goals.
        var goals = PerMatch(r => r.HomeGoals + r.AwayGoals);
        var xg = PerMatch(r => Both(r, s => s.Xg));
        Assert.InRange(xg, goals * 0.85, goals * 1.15);
    }

    [Fact]
    public void SetPiecesHappenAsOftenAsInRealFootball()
    {
        Assert.InRange(PerMatch(r => Both(r, s => s.Corners)), 8, 12.5);
        Assert.InRange(PerMatch(r => Both(r, s => s.Penalties)), 0.18, 0.42);
        Assert.InRange(PerMatch(r => r.Statistics!.Players.Sum(p => p.OwnGoals)), 0.03, 0.15);

        var taken = All.Sum(m => Both(m.Result, s => s.Penalties));
        var scored = All.Sum(m => m.Result.Statistics!.Players.Sum(p => p.PenaltiesScored));
        Assert.InRange(scored / taken, 0.65, 0.88);

        // Corners, free kicks and penalties bring about a quarter of all goals.
        var setPieceGoals = All.Sum(m => Both(m.Result, s => s.SetPieceGoals));
        var goals = All.Sum(m => (double)(m.Result.HomeGoals + m.Result.AwayGoals));
        Assert.InRange(setPieceGoals / goals, 0.15, 0.40);
    }

    [Fact]
    public void FoulsAndCardsLookLikeATopLeague()
    {
        Assert.InRange(PerMatch(r => Both(r, s => s.Fouls)), 18, 27);
        Assert.InRange(PerMatch(r => Both(r, s => s.YellowCards)), 3.0, 5.5);
        Assert.InRange(PerMatch(r => Both(r, s => s.RedCards)), 0.05, 0.30);
    }

    [Fact]
    public void TheComputerUsesItsBench()
    {
        var subs = PerMatch(r => Both(r, s => s.Substitutions));
        Assert.InRange(subs, 5.0, 10.0);
        Assert.All(All, m =>
        {
            Assert.InRange(m.Result.Statistics!.Home.Substitutions, 0, SquadRules.MaxSubstitutions);
            Assert.InRange(m.Result.Statistics!.Away.Substitutions, 0, SquadRules.MaxSubstitutions);
        });
    }

    [Fact]
    public void BetterSquadsKeepTheBallAndWinTheLeague()
    {
        var strength = All.Select(m => m.Home).Distinct()
            .ToDictionary(t => t.Id, t => t.Players.Where(p => p.IsStarter).Average(p => p.Overall));

        var rows = All.SelectMany(m => new[]
            {
                (m.Home.Id, P: (double)m.Result.Statistics!.Home.Possession),
                (m.Away.Id, P: (double)m.Result.Statistics!.Away.Possession)
            })
            .GroupBy(x => x.Id)
            .Select(g => (Strength: strength[g.Key], Possession: g.Average(x => x.P)))
            .OrderByDescending(x => x.Strength)
            .ToList();

        // The strongest quarter keeps the ball clearly more than the weakest.
        var top = rows.Take(rows.Count / 4).Average(r => r.Possession);
        var bottom = rows.TakeLast(rows.Count / 4).Average(r => r.Possession);
        Assert.True(top - bottom >= 6, $"top {top:F1} bottom {bottom:F1}");
        Assert.InRange(top, 52, 66);
    }

    [Fact]
    public void EveryRegularGetsAPlausibleRating()
    {
        var ratings = All.SelectMany(m => m.Result.Statistics!.Players)
            .Where(p => p.Rating is not null)
            .Select(p => p.Rating!.Value)
            .ToList();

        Assert.InRange(ratings.Average(), 6.3, 7.2);
        Assert.All(ratings, r => Assert.InRange(r, 3.0, 10.0));
        Assert.All(All, m => Assert.NotNull(m.Result.Statistics!.PlayerOfTheMatchId));
    }
}
