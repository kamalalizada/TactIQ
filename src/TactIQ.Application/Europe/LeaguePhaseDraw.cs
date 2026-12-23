namespace TactIQ.Application.Europe;

public record DrawEntrant(Guid TeamId, string Country, double Strength);

public record DrawnMatch(int Round, Guid HomeTeamId, Guid AwayTeamId);

/// <summary>
/// The league-phase draw. Clubs are seeded into four pots by strength. Each
/// club then meets two clubs from every pot, one at home and one away; the
/// Conference League skips a club's own pot, so it plays six instead of eight.
///
/// No club meets a compatriot, none meets more than two clubs from any one
/// country, and no pair meets twice. The matches are then split into rounds in
/// which every club plays exactly once.
/// </summary>
public static class LeaguePhaseDraw
{
    public const int PotCount = 4;

    private const int MaxOpponentsFromOneCountry = 2;
    private const int Redraws = 40;
    private const int PairingAttempts = 300;
    private const int RoundAttempts = 60;

    public static IReadOnlyList<DrawnMatch> Draw(
        IReadOnlyList<DrawEntrant> entrants,
        bool includeOwnPot,
        Random random)
    {
        if (entrants.Count % PotCount != 0 || entrants.Count < PotCount * 3)
            throw new ArgumentException("Liqa mərhələsinə ən azı 12 klub lazımdır və sayı 4-ə bölünməlidir.", nameof(entrants));

        if (entrants.Select(e => e.TeamId).Distinct().Count() != entrants.Count)
            throw new ArgumentException("Bir klub püşkə iki dəfə düşə bilməz.", nameof(entrants));

        var pots = Pots(entrants);

        for (var redraw = 0; redraw < Redraws; redraw++)
        {
            var pairs = DrawPairs(pots, includeOwnPot, random);
            if (pairs is null)
                continue;

            var matchesPerClub = (includeOwnPot ? PotCount : PotCount - 1) * 2;
            var rounds = SplitIntoRounds(entrants.Select(e => e.TeamId).ToList(), pairs, matchesPerClub, random);
            if (rounds is not null)
                return rounds;
        }

        throw new InvalidOperationException("Liqa mərhələsinin püşkünü atmaq alınmadı.");
    }

    /// <summary>
    /// Seeds clubs into pots by strength, with at most a few compatriots in
    /// each. Clubs inside a pot meet each other, so a pot that was mostly one
    /// country could not be drawn at all.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<DrawEntrant>> Pots(IReadOnlyList<DrawEntrant> entrants)
    {
        var potSize = entrants.Count / PotCount;
        var cap = Math.Max(1, potSize / 3);

        var remaining = entrants
            .OrderByDescending(e => e.Strength)
            .ThenBy(e => e.TeamId)
            .ToList();

        var pots = new List<IReadOnlyList<DrawEntrant>>();

        for (var p = 0; p < PotCount; p++)
        {
            var pot = new List<DrawEntrant>();

            foreach (var club in remaining)
            {
                if (pot.Count == potSize)
                    break;

                // The last pot takes whoever is left.
                if (p == PotCount - 1 || pot.Count(c => c.Country == club.Country) < cap)
                    pot.Add(club);
            }

            // A pot the cap kept short is topped up from the strongest left over.
            foreach (var club in remaining.Where(c => !pot.Contains(c)))
            {
                if (pot.Count == potSize)
                    break;

                pot.Add(club);
            }

            remaining.RemoveAll(pot.Contains);
            pots.Add(pot);
        }

        SpreadCompatriots(pots, cap);
        return pots;
    }

    /// <summary>
    /// The last pot takes whoever is left, which can leave it crowded with one
    /// country. Each extra compatriot is swapped with the nearest club from a
    /// neighbouring pot that has room for it, so strength still decides pots
    /// as far as it can.
    /// </summary>
    private static void SpreadCompatriots(List<IReadOnlyList<DrawEntrant>> pots, int cap)
    {
        var lists = pots.Select(p => p.ToList()).ToList();

        for (var p = lists.Count - 1; p >= 0; p--)
        {
            foreach (var crowded in lists[p].GroupBy(c => c.Country).Where(g => g.Count() > cap).ToList())
            {
                var extra = crowded.Count() - cap;

                foreach (var neighbour in new[] { p - 1, p + 1, p - 2, p + 2, p - 3, p + 3 })
                {
                    if (extra == 0 || neighbour < 0 || neighbour >= lists.Count)
                        continue;

                    while (extra > 0 && lists[neighbour].Count(c => c.Country == crowded.Key) < cap)
                    {
                        var leaving = (neighbour < p
                                ? lists[p].Where(c => c.Country == crowded.Key).OrderByDescending(c => c.Strength)
                                : lists[p].Where(c => c.Country == crowded.Key).OrderBy(c => c.Strength))
                            .First();

                        var candidates = lists[neighbour]
                            .Where(c => c.Country != crowded.Key
                                        && lists[p].Count(x => x.Country == c.Country) < cap);

                        var arriving = (neighbour < p
                                ? candidates.OrderBy(c => c.Strength)
                                : candidates.OrderByDescending(c => c.Strength))
                            .FirstOrDefault();

                        if (arriving is null)
                            break;

                        lists[p].Remove(leaving);
                        lists[neighbour].Remove(arriving);
                        lists[p].Add(arriving);
                        lists[neighbour].Add(leaving);
                        extra--;
                    }
                }
            }
        }

        for (var p = 0; p < pots.Count; p++)
            pots[p] = lists[p].OrderByDescending(c => c.Strength).ThenBy(c => c.TeamId).ToList();
    }

    /// <summary>
    /// For every ordered pair of pots (P, Q) a one-to-one map saying which club
    /// of Q each club of P hosts. A pot's map onto itself has no club hosting
    /// itself and no two clubs hosting each other.
    /// </summary>
    private static List<(Guid Home, Guid Away)>? DrawPairs(
        IReadOnlyList<IReadOnlyList<DrawEntrant>> pots,
        bool includeOwnPot,
        Random random)
    {
        for (var attempt = 0; attempt < PairingAttempts; attempt++)
        {
            var state = new DrawState(pots.SelectMany(p => p).ToList());

            var maps = new List<(int P, int Q)>();
            for (var p = 0; p < PotCount; p++)
            for (var q = 0; q < PotCount; q++)
            {
                if (p != q || includeOwnPot)
                    maps.Add((p, q));
            }

            // Hardest first: a pot onto itself has the fewest legal answers.
            var ordered = maps
                .OrderBy(m => m.P == m.Q ? 0 : 1)
                .ThenBy(_ => random.Next())
                .ToList();

            var ok = true;
            foreach (var (p, q) in ordered)
            {
                if (!state.TryMap(pots[p], pots[q], p == q, random))
                {
                    ok = false;
                    break;
                }
            }

            if (ok)
                return state.Pairs;
        }

        return null;
    }

    private sealed class DrawState(IReadOnlyList<DrawEntrant> clubs)
    {
        private const int StepBudget = 20_000;

        private readonly Dictionary<Guid, string> _country = clubs.ToDictionary(c => c.TeamId, c => c.Country);
        private readonly Dictionary<Guid, Dictionary<string, int>> _fromCountry =
            clubs.ToDictionary(c => c.TeamId, _ => new Dictionary<string, int>());
        private readonly HashSet<(Guid, Guid)> _met = [];

        public List<(Guid Home, Guid Away)> Pairs { get; } = [];

        public bool TryMap(IReadOnlyList<DrawEntrant> from, IReadOnlyList<DrawEntrant> to, bool samePot, Random random)
        {
            var hosts = from.Select(c => c.TeamId).OrderBy(_ => random.Next()).ToList();
            var guests = to.Select(c => c.TeamId).ToList();
            var used = new HashSet<Guid>();
            var chosen = new Guid[hosts.Count];
            var steps = 0;

            if (!Assign(0))
                return false;

            for (var i = 0; i < hosts.Count; i++)
                Pairs.Add((hosts[i], chosen[i]));

            return true;

            bool Assign(int index)
            {
                if (index == hosts.Count)
                    return true;

                if (++steps > StepBudget)
                    return false;

                var host = hosts[index];

                foreach (var guest in guests.OrderBy(_ => random.Next()))
                {
                    if (used.Contains(guest) || !CanMeet(host, guest))
                        continue;

                    Meet(host, guest);
                    used.Add(guest);
                    chosen[index] = guest;

                    if (Assign(index + 1))
                        return true;

                    used.Remove(guest);
                    Unmeet(host, guest);
                }

                return false;
            }
        }

        private bool CanMeet(Guid a, Guid b)
        {
            if (a == b || _met.Contains((a, b)))
                return false;

            var countryA = _country[a];
            var countryB = _country[b];

            return countryA != countryB
                   && _fromCountry[a].GetValueOrDefault(countryB) < MaxOpponentsFromOneCountry
                   && _fromCountry[b].GetValueOrDefault(countryA) < MaxOpponentsFromOneCountry;
        }

        private void Meet(Guid a, Guid b)
        {
            _met.Add((a, b));
            _met.Add((b, a));
            Bump(a, _country[b], 1);
            Bump(b, _country[a], 1);
        }

        private void Unmeet(Guid a, Guid b)
        {
            _met.Remove((a, b));
            _met.Remove((b, a));
            Bump(a, _country[b], -1);
            Bump(b, _country[a], -1);
        }

        private void Bump(Guid club, string country, int by)
        {
            var counts = _fromCountry[club];
            counts[country] = counts.GetValueOrDefault(country) + by;
        }
    }

    /// <summary>
    /// Splits the matches into rounds by taking out one perfect matching at a
    /// time. Not every set of matches splits cleanly, so it retries with a
    /// different order before giving up on the draw.
    /// </summary>
    private static List<DrawnMatch>? SplitIntoRounds(
        List<Guid> clubs,
        List<(Guid Home, Guid Away)> pairs,
        int roundCount,
        Random random)
    {
        for (var attempt = 0; attempt < RoundAttempts; attempt++)
        {
            var remaining = pairs.ToList();
            var result = new List<DrawnMatch>();
            var ok = true;

            for (var round = 1; round <= roundCount; round++)
            {
                var matching = PerfectMatching(clubs, remaining, random);
                if (matching is null)
                {
                    ok = false;
                    break;
                }

                foreach (var pair in matching)
                {
                    remaining.Remove(pair);
                    result.Add(new DrawnMatch(round, pair.Home, pair.Away));
                }
            }

            if (ok)
                return result;
        }

        return null;
    }

    private static List<(Guid Home, Guid Away)>? PerfectMatching(
        List<Guid> clubs,
        List<(Guid Home, Guid Away)> pairs,
        Random random)
    {
        var edges = clubs.ToDictionary(c => c, _ => new List<(Guid Home, Guid Away)>());
        foreach (var pair in pairs.OrderBy(_ => random.Next()))
        {
            edges[pair.Home].Add(pair);
            edges[pair.Away].Add(pair);
        }

        var free = new HashSet<Guid>(clubs);
        var chosen = new List<(Guid Home, Guid Away)>();
        var steps = 0;

        return Search() ? chosen : null;

        bool Search()
        {
            if (free.Count == 0)
                return true;

            if (++steps > 50_000)
                return false;

            // The club with the fewest ways left to be matched goes first.
            Guid club = default;
            var fewest = int.MaxValue;
            foreach (var c in free)
            {
                var options = edges[c].Count(e => free.Contains(e.Home) && free.Contains(e.Away));
                if (options < fewest)
                {
                    fewest = options;
                    club = c;
                }
            }

            if (fewest == 0)
                return false;

            foreach (var edge in edges[club])
            {
                if (!free.Contains(edge.Home) || !free.Contains(edge.Away))
                    continue;

                free.Remove(edge.Home);
                free.Remove(edge.Away);
                chosen.Add(edge);

                if (Search())
                    return true;

                chosen.RemoveAt(chosen.Count - 1);
                free.Add(edge.Home);
                free.Add(edge.Away);
            }

            return false;
        }
    }
}
