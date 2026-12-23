using TactIQ.Application.Europe;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Playoffs;

/// <summary>
/// The rules of a second division's promotion play-off. Its third to sixth,
/// leaving out any reserve team, meet in single-match semi-finals, third
/// against sixth and fourth against fifth, at the better-placed club. The
/// winners meet in a final at the better-placed of the two. A level match is
/// settled on penalties. Semi-finals are played in the season's second-last
/// week and the final in its last, both on the league day.
/// </summary>
public static class PromotionPlayoff
{
    /// <summary>How many of the second division go up without a play-off.</summary>
    public const int DirectPlaces = 2;

    /// <summary>How many play it.</summary>
    public const int Places = 4;

    /// <summary>
    /// Who plays, best placed first: the four after the clubs going up
    /// outright, among those that may go up.
    /// </summary>
    public static IReadOnlyList<Guid> Seeds(IReadOnlyList<Guid> table, Func<Guid, bool> mayGoUp) =>
        table.Where(mayGoUp).Skip(DirectPlaces).Take(Places).ToList();

    public static string NameOf(Competition league) => $"{league.Name} pley-off";

    /// <summary>The play-off and its semi-finals; null when too few may take part.</summary>
    public static Competition? Create(Guid seasonId, Competition league, IReadOnlyList<Guid> seeds, int seasonLength)
    {
        if (seeds.Count < Places)
            return null;

        var competition = new Competition
        {
            Id = Guid.NewGuid(),
            SeasonId = seasonId,
            Name = NameOf(league),
            Country = league.Country,
            Division = league.Division,
            Kind = CompetitionKind.PromotionPlayoff,
            TeamCount = Places,
            CurrentRound = CupRound.SemiFinal
        };

        competition.Entries = seeds
            .Select(id => new CompetitionEntry { CompetitionId = competition.Id, TeamId = id })
            .ToList();

        competition.Matches =
        [
            Tie(competition, CupRound.SemiFinal, seeds[0], seeds[3], seasonLength - 1, "1"),
            Tie(competition, CupRound.SemiFinal, seeds[1], seeds[2], seasonLength - 1, "2")
        ];

        return competition;
    }

    /// <summary>
    /// The seeds read back from the semi-finals: the first is first against
    /// fourth, the second second against third, each at the better-placed club.
    /// </summary>
    public static IReadOnlyList<Guid> SeedsOf(IReadOnlyList<Match> semiFinals)
    {
        var first = semiFinals.Single(m => m.GroupName == "1");
        var second = semiFinals.Single(m => m.GroupName == "2");
        return [first.HomeTeamId, second.HomeTeamId, second.AwayTeamId, first.AwayTeamId];
    }

    /// <summary>The final, at the better-placed of the two semi-final winners.</summary>
    public static Match Final(Competition playoff, IReadOnlyList<Guid> seeds, Guid a, Guid b, int seasonLength)
    {
        var (home, away) = Rank(seeds, a) <= Rank(seeds, b) ? (a, b) : (b, a);
        return Tie(playoff, CupRound.Final, home, away, seasonLength, null);
    }

    private static int Rank(IReadOnlyList<Guid> seeds, Guid id)
    {
        var index = seeds.ToList().IndexOf(id);
        return index < 0 ? int.MaxValue : index;
    }

    private static Match Tie(Competition playoff, CupRound round, Guid home, Guid away, int week, string? group) => new()
    {
        CompetitionId = playoff.Id,
        Round = round,
        // A single match is a tie of one leg, so a level score goes to penalties.
        TieId = Guid.NewGuid(),
        WeekNumber = week,
        Day = SeasonCalendar.LeagueDay,
        GroupName = group,
        HomeTeamId = home,
        AwayTeamId = away
    };
}
