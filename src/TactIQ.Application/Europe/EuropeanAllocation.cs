using TactIQ.Domain.Enums;

namespace TactIQ.Application.Europe;

/// <summary>
/// Which clubs play in Europe. Each league has a fixed number of places in each
/// competition, taken in finishing order: Champions League first, then the
/// Europa League from the next places, then the Conference League.
/// </summary>
public static class EuropeanAllocation
{
    public static readonly IReadOnlyList<CompetitionKind> Competitions =
        [CompetitionKind.ChampionsLeague, CompetitionKind.EuropaLeague, CompetitionKind.ConferenceLeague];

    /// <summary>
    /// Each league's places, as UEFA's 2026/27 access list gives them from the
    /// 2025 association ranking, in ranking order. A country's cup winner
    /// takes its first Europa League place; if he has already qualified
    /// through the league, or the save has no cup yet, it goes to the next
    /// club in the table.
    /// Qualifying rounds are not played, so a club entering them goes straight
    /// into the league phase. England and Spain carry 2026/27's two European
    /// Performance Spots.
    /// </summary>
    private static readonly (string Country, int Ucl, int Uel, int Uecl)[] AccessList =
    [
        ("England", 5, 2, 1),      // 1
        ("Italy", 4, 2, 1),        // 2
        ("Spain", 5, 2, 1),        // 3
        ("Germany", 4, 2, 1),      // 4
        ("France", 4, 2, 1),       // 5
        ("Netherlands", 3, 2, 1),  // 6
        ("Portugal", 2, 2, 1),     // 7
        ("Belgium", 2, 2, 1),      // 8
        ("Turkey", 2, 2, 1),       // 10
        ("Austria", 2, 1, 2),      // 13
        ("Scotland", 2, 1, 2),     // 14
        ("Denmark", 1, 1, 2),      // 16
        ("Switzerland", 1, 1, 2),  // 17
    ];

    /// <summary>
    /// How many leagues a save needs before the Europa and Conference leagues
    /// grow to the full 36. With fewer, they stay smaller, so Europe does not
    /// take most of every table.
    /// </summary>
    public const int LeaguesForFullSize = 12;

    public static int Size(CompetitionKind kind, int leagueCount = LeaguesForFullSize) => kind switch
    {
        CompetitionKind.ChampionsLeague => 36,
        CompetitionKind.EuropaLeague => leagueCount >= LeaguesForFullSize ? 36 : 24,
        CompetitionKind.ConferenceLeague => leagueCount >= LeaguesForFullSize ? 36 : 16,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a European competition.")
    };

    public static (int Ucl, int Uel, int Uecl) Slots(string country) =>
        AccessList.FirstOrDefault(a => a.Country == country) is { Country: not null } entry
            ? (entry.Ucl, entry.Uel, entry.Uecl)
            : (0, 0, 0);

    /// <summary>Ranking order, which is also the order unfilled places are handed out in.</summary>
    private static int RankOf(string country)
    {
        var index = Array.FindIndex(AccessList, a => a.Country == country);
        return index >= 0 ? index : AccessList.Length;
    }

    /// <param name="rankingByCountry">Each league's clubs, best first.</param>
    /// <param name="cupWinners">Each country's cup winner, where there was one.</param>
    public static IReadOnlyDictionary<CompetitionKind, IReadOnlyList<Guid>> Pick(
        IReadOnlyDictionary<string, IReadOnlyList<Guid>> rankingByCountry,
        IReadOnlyDictionary<string, Guid>? cupWinners = null)
    {
        var picked = Competitions.ToDictionary(k => k, _ => new List<Guid>());
        var taken = new HashSet<Guid>();
        var next = rankingByCountry.Keys.ToDictionary(c => c, _ => 0);

        var countries = rankingByCountry.Keys
            .OrderBy(RankOf)
            .ThenBy(c => c, StringComparer.Ordinal)
            .ToList();

        int SizeOf(CompetitionKind kind) => Size(kind, countries.Count);

        foreach (var kind in Competitions)
        {
            foreach (var country in countries)
            {
                var (ucl, uel, uecl) = Slots(country);
                var places = kind switch
                {
                    CompetitionKind.ChampionsLeague => ucl,
                    CompetitionKind.EuropaLeague => uel,
                    _ => uecl
                };

                var start = 0;

                // The cup winner's place comes first, unless the league has
                // already put him in the Champions League. He need not be in
                // the top flight's table: a second-division club that wins
                // the cup goes to Europe on it.
                if (kind == CompetitionKind.EuropaLeague && places > 0
                    && cupWinners is not null && cupWinners.TryGetValue(country, out var winner)
                    && picked[kind].Count < SizeOf(kind)
                    && taken.Add(winner))
                {
                    picked[kind].Add(winner);
                    start = 1;
                }

                for (var i = start; i < places && picked[kind].Count < SizeOf(kind); i++)
                {
                    if (TakeNext(country) is { } club)
                        picked[kind].Add(club);
                }
            }

            // A short competition takes the best clubs not yet placed, one
            // country at a time, until it is full or nobody is left.
            var progress = true;
            while (picked[kind].Count < SizeOf(kind) && progress)
            {
                progress = false;

                foreach (var country in countries)
                {
                    if (picked[kind].Count >= SizeOf(kind))
                        break;

                    if (TakeNext(country) is { } club)
                    {
                        picked[kind].Add(club);
                        progress = true;
                    }
                }
            }
        }

        return picked.ToDictionary(p => p.Key, p => (IReadOnlyList<Guid>)p.Value);

        Guid? TakeNext(string country)
        {
            var ranking = rankingByCountry[country];

            while (next[country] < ranking.Count)
            {
                var club = ranking[next[country]++];
                if (taken.Add(club))
                    return club;
            }

            return null;
        }
    }
}
