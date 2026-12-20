using TactIQ.Application.Europe;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class KnockoutBracketTests
{
    private static List<Guid> Ranked(int count) => Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToList();

    private static int RankOf(List<Guid> ranked, Guid id) => ranked.IndexOf(id) + 1;

    [Theory]
    [InlineData(36, 16, CupRound.RoundOf16)]
    [InlineData(24, 16, CupRound.RoundOf16)]
    [InlineData(16, 8, CupRound.QuarterFinal)]
    public void TheBracketSizeFollowsTheEntrants(int entrants, int bracket, CupRound first)
    {
        Assert.Equal(bracket, KnockoutBracket.BracketSize(entrants));
        Assert.Equal(first, KnockoutBracket.FirstKnockoutRound(entrants));
    }

    [Fact]
    public void NinthToTwentyFourthPlayOffAndTheRestAreOut()
    {
        var ranked = Ranked(36);

        var pairs = KnockoutBracket.Playoffs(ranked);

        Assert.Equal(
            [(9, 24), (10, 23), (11, 22), (12, 21), (13, 20), (14, 19), (15, 18), (16, 17)],
            pairs.Select(p => (RankOf(ranked, p.Seed), RankOf(ranked, p.Other))));
    }

    [Fact]
    public void TheConferenceLeaguePlaysOffFifthToTwelfth()
    {
        var ranked = Ranked(16);

        var pairs = KnockoutBracket.Playoffs(ranked);

        Assert.Equal(
            [(5, 12), (6, 11), (7, 10), (8, 9)],
            pairs.Select(p => (RankOf(ranked, p.Seed), RankOf(ranked, p.Other))));
    }

    [Fact]
    public void TheTopSeedMeetsTheWinnerOfTheLowestPlayOff()
    {
        var ranked = Ranked(36);
        var playoffWinners = KnockoutBracket.Playoffs(ranked).Select(p => p.Other).ToList(); // underdogs all win

        var first = KnockoutBracket.FirstRound(ranked, playoffWinners);

        Assert.Equal(8, first.Count);
        Assert.Equal((1, 17), (RankOf(ranked, first[0].Seed), RankOf(ranked, first[0].Other)));
        Assert.Equal((8, 24), (RankOf(ranked, first[7].Seed), RankOf(ranked, first[7].Other)));
    }

    [Fact]
    public void TheBracketKeepsTheTopTwoSeedsApartUntilTheFinal()
    {
        Assert.Equal([1, 8, 4, 5, 2, 7, 3, 6], KnockoutBracket.BracketOrder(8));
        Assert.Equal([1, 4, 2, 3], KnockoutBracket.BracketOrder(4));
    }

    [Fact]
    public void WinnersArePairedInBracketOrder()
    {
        var winners = Ranked(4);

        var next = KnockoutBracket.NextRound(winners);

        Assert.Equal([(winners[0], winners[1]), (winners[2], winners[3])], next);
    }
}
