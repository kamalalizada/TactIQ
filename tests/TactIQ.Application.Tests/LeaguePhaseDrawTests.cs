using System.Diagnostics;
using TactIQ.Application.Europe;

namespace TactIQ.Application.Tests;

public class LeaguePhaseDrawTests
{
    private static readonly string[] Countries =
        ["England", "Spain", "Italy", "Germany", "France", "Portugal", "Netherlands", "Turkey"];

    /// <summary>
    /// Clubs dealt by country, the strongest leagues' clubs strongest, which
    /// crowds the top pot with as few countries as possible.
    /// </summary>
    private static List<DrawEntrant> Entrants(params int[] perCountry)
    {
        var entrants = new List<DrawEntrant>();
        for (var c = 0; c < perCountry.Length; c++)
        for (var i = 0; i < perCountry[c]; i++)
            entrants.Add(new DrawEntrant(Guid.NewGuid(), Countries[c], 90 - c * 2 - i * 0.5));

        return entrants;
    }

    public static TheoryData<int[], bool, int> Shapes => new()
    {
        { [5, 5, 5, 5, 4, 4, 4, 4], true, 8 },   // Champions League
        { [6, 6, 6, 6, 4, 0, 4, 4], true, 8 },   // ... with Portugal missing
        { [3, 3, 3, 3, 3, 3, 3, 3], true, 8 },   // Europa League
        { [2, 2, 2, 2, 2, 2, 2, 2], false, 6 },  // Conference League
    };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void EveryDrawKeepsTheRules(int[] perCountry, bool includeOwnPot, int matchesPerClub)
    {
        var stopwatch = Stopwatch.StartNew();

        for (var seed = 1; seed <= 25; seed++)
        {
            var entrants = Entrants(perCountry);
            var country = entrants.ToDictionary(e => e.TeamId, e => e.Country);

            var matches = LeaguePhaseDraw.Draw(entrants, includeOwnPot, new Random(seed));

            foreach (var club in entrants.Select(e => e.TeamId))
            {
                var own = matches.Where(m => m.HomeTeamId == club || m.AwayTeamId == club).ToList();
                var opponents = own.Select(m => m.HomeTeamId == club ? m.AwayTeamId : m.HomeTeamId).ToList();

                Assert.Equal(matchesPerClub, own.Count);
                Assert.Equal(matchesPerClub / 2, own.Count(m => m.HomeTeamId == club));
                Assert.Equal(opponents.Count, opponents.Distinct().Count());
                Assert.DoesNotContain(opponents, o => country[o] == country[club]);
                Assert.All(opponents.GroupBy(o => country[o]), g => Assert.True(g.Count() <= 2));
            }

            var rounds = matches.GroupBy(m => m.Round).ToList();
            Assert.Equal(matchesPerClub, rounds.Count);
            Assert.All(rounds, round =>
            {
                var playing = round.SelectMany(m => new[] { m.HomeTeamId, m.AwayTeamId }).ToList();
                Assert.Equal(entrants.Count, playing.Count);
                Assert.Equal(entrants.Count, playing.Distinct().Count());
            });
        }

        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10), $"25 draws took {stopwatch.Elapsed}.");
    }

    [Fact]
    public void TheSameSeedDrawsTheSameMatches()
    {
        var entrants = Entrants(5, 5, 5, 5, 4, 4, 4, 4);

        var first = LeaguePhaseDraw.Draw(entrants, true, new Random(7));
        var second = LeaguePhaseDraw.Draw(entrants, true, new Random(7));

        Assert.Equal(first, second);
    }

    [Fact]
    public void ClubsMeetTwoFromEveryPot()
    {
        var entrants = Entrants(5, 5, 5, 5, 4, 4, 4, 4);
        var pots = LeaguePhaseDraw.Pots(entrants);
        var potOf = pots.SelectMany((pot, i) => pot.Select(c => (c.TeamId, i))).ToDictionary(x => x.TeamId, x => x.i);

        var matches = LeaguePhaseDraw.Draw(entrants, true, new Random(3));

        foreach (var club in entrants.Select(e => e.TeamId))
        {
            var opponents = matches
                .Where(m => m.HomeTeamId == club || m.AwayTeamId == club)
                .Select(m => m.HomeTeamId == club ? m.AwayTeamId : m.HomeTeamId);

            Assert.All(opponents.GroupBy(o => potOf[o]), g => Assert.Equal(2, g.Count()));
        }
    }

    [Fact]
    public void PotsFollowStrength()
    {
        var entrants = Entrants(5, 5, 5, 5, 4, 4, 4, 4);

        var pots = LeaguePhaseDraw.Pots(entrants);

        Assert.All(pots, pot => Assert.Equal(9, pot.Count));
        Assert.Contains(entrants.MaxBy(e => e.Strength)!, pots[0]);
        Assert.Contains(entrants.MinBy(e => e.Strength)!, pots[3]);
        Assert.All(pots, pot => Assert.All(pot.GroupBy(c => c.Country), g => Assert.True(g.Count() <= 3)));
    }
}
