using TactIQ.Domain.Enums;

namespace TactIQ.Application.Europe;

/// <summary>
/// The knockout rounds after a league phase. The best-placed clubs go straight
/// into the bracket; the next sixteen (or eight) play off for the remaining
/// places. The bracket is fixed from the table, so the top two cannot meet
/// before the final.
///
/// In every pair the first club is the better placed one, and it plays the
/// second leg at home.
/// </summary>
public static class KnockoutBracket
{
    public static int BracketSize(int entrants) => entrants >= 24 ? 16 : 8;

    public static CupRound FirstKnockoutRound(int entrants) =>
        BracketSize(entrants) == 16 ? CupRound.RoundOf16 : CupRound.QuarterFinal;

    /// <summary>How many clubs go straight into the bracket.</summary>
    public static int DirectPlaces(int entrants) => BracketSize(entrants) / 2;

    /// <summary>The last place that still plays on after the league phase.</summary>
    public static int LastPlayoffPlace(int entrants) => DirectPlaces(entrants) * 3;

    /// <summary>Pair k (from 1) is place D+k against place 3D+1−k, where D is <see cref="DirectPlaces"/>.</summary>
    public static IReadOnlyList<(Guid Seed, Guid Other)> Playoffs(IReadOnlyList<Guid> ranked)
    {
        var direct = DirectPlaces(ranked.Count);
        var last = LastPlayoffPlace(ranked.Count);

        if (ranked.Count < last)
            throw new ArgumentException($"Pley-offa ən azı {last} klub lazımdır.", nameof(ranked));

        return Enumerable.Range(1, direct)
            .Select(k => (ranked[direct + k - 1], ranked[last - k]))
            .ToList();
    }

    /// <summary>
    /// Seed i meets the winner of play-off pair D+1−i, so the top seed gets
    /// the winner of the tie between the lowest play-off places. Listed by seed.
    /// </summary>
    public static IReadOnlyList<(Guid Seed, Guid Other)> FirstRound(
        IReadOnlyList<Guid> ranked, IReadOnlyList<Guid> playoffWinners)
    {
        var direct = DirectPlaces(ranked.Count);

        if (playoffWinners.Count != direct)
            throw new ArgumentException($"Pley-offun {direct} qalibi olmalıdır.", nameof(playoffWinners));

        return Enumerable.Range(1, direct)
            .Select(i => (ranked[i - 1], playoffWinners[direct - i]))
            .ToList();
    }

    /// <summary>
    /// The order the first round's ties are listed in, by seed, so that each
    /// adjacent pair of ties meets in the next round.
    /// </summary>
    public static IReadOnlyList<int> BracketOrder(int ties)
    {
        IReadOnlyList<int> order = [1];

        while (order.Count < ties)
        {
            var size = order.Count * 2;
            order = order.SelectMany(s => new[] { s, size + 1 - s }).ToList();
        }

        if (order.Count != ties)
            throw new ArgumentException("Pley-off cədvəlində qarşılaşmaların sayı 2-nin qüvvəti olmalıdır.", nameof(ties));

        // Doubling gives the standard seeding: 1,8,4,5,2,7,3,6 for eight ties.
        return order;
    }

    /// <summary>Pairs winners as they stand side by side in the bracket.</summary>
    public static IReadOnlyList<(Guid First, Guid Second)> NextRound(IReadOnlyList<Guid> winnersInBracketOrder)
    {
        if (winnersInBracketOrder.Count % 2 != 0)
            throw new ArgumentException("Turda qaliblərin sayı cüt olmalıdır.", nameof(winnersInBracketOrder));

        return Enumerable.Range(0, winnersInBracketOrder.Count / 2)
            .Select(i => (winnersInBracketOrder[2 * i], winnersInBracketOrder[2 * i + 1]))
            .ToList();
    }

    /// <summary>The round after this one, or null after the final.</summary>
    public static CupRound? After(CupRound round, int entrants) => round switch
    {
        CupRound.LeaguePhase => CupRound.KnockoutPlayoff,
        CupRound.KnockoutPlayoff => FirstKnockoutRound(entrants),
        CupRound.RoundOf16 => CupRound.QuarterFinal,
        CupRound.QuarterFinal => CupRound.SemiFinal,
        CupRound.SemiFinal => CupRound.Final,
        _ => null
    };
}
