using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// Up and down between a country's top flight and the tier below it: the
/// bottom clubs of the one change places with the top clubs of the other.
/// The second division's top two go up outright and the third place is won
/// in its play-off (<see cref="Playoffs.PromotionPlayoff"/>); a season without
/// one, as an older save, sends its third up directly.
/// </summary>
public static class Promotion
{
    /// <summary>How many clubs go each way.</summary>
    public const int Places = 3;

    /// <summary>A club that changed league, and the two leagues it moved between.</summary>
    public sealed record Move(Guid TeamId, string TeamName, string Country, string From, string To, bool Up);

    /// <summary>
    /// Which clubs swap. A second team can never go up; the next club below it
    /// takes the place. Fewer clubs move only when the lower league has too few
    /// that may go up. With a play-off winner the third place is theirs.
    /// </summary>
    public static (IReadOnlyList<Guid> Down, IReadOnlyList<Guid> Up) Pick(
        IReadOnlyList<Guid> topTable, IReadOnlyList<Guid> lowerTable, Func<Guid, bool> mayGoUp,
        Guid? playoffWinner = null)
    {
        var eligible = lowerTable.Where(mayGoUp).ToList();
        var up = playoffWinner is { } winner
            ? eligible.Take(Playoffs.PromotionPlayoff.DirectPlaces).Append(winner).Distinct().ToList()
            : eligible.Take(Places).ToList();
        var down = topTable.Skip(Math.Max(0, topTable.Count - up.Count)).ToList();

        return (down, up);
    }

    /// <summary>
    /// Moves the clubs between each country's leagues, entries and tier both,
    /// and says who went where. The tables are each league's final order.
    /// </summary>
    public static IReadOnlyList<Move> Apply(
        IReadOnlyList<Competition> competitions,
        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> tables,
        IReadOnlyList<Team> clubs)
    {
        var byId = clubs.ToDictionary(c => c.Id);
        var moves = new List<Move>();

        var leagues = competitions.Where(c => c.Kind == CompetitionKind.League && c.Country is not null);

        foreach (var country in leagues.GroupBy(c => c.Country!))
        {
            var top = country.FirstOrDefault(c => c.Division == 1);
            var lower = country.FirstOrDefault(c => c.Division == 2);

            if (top is null || lower is null
                || !tables.TryGetValue(top.Id, out var topTable)
                || !tables.TryGetValue(lower.Id, out var lowerTable))
                continue;

            var playoff = competitions.FirstOrDefault(c => c.Kind == CompetitionKind.PromotionPlayoff
                                                           && c.Country == country.Key);

            var (down, up) = Pick(topTable, lowerTable,
                id => byId.TryGetValue(id, out var club) && !club.IsReserveTeam,
                playoff?.WinnerTeamId);

            foreach (var id in down)
                moves.Add(Shift(id, top, lower, up: false));

            foreach (var id in up)
                moves.Add(Shift(id, lower, top, up: true));
        }

        return moves;

        Move Shift(Guid id, Competition from, Competition to, bool up)
        {
            // A new entry rather than the old one carried across: the old goes
            // with its league's collection, which is how the save deletes it.
            // The new one is left without an id so the save sees it as new.
            var entry = from.Entries.First(e => e.TeamId == id);
            from.Entries.Remove(entry);
            to.Entries.Add(new CompetitionEntry { CompetitionId = to.Id, TeamId = id });

            var club = byId[id];
            Finances.Wages.ChangeDivision(club, to.Division);

            return new Move(id, club.Name, club.Country, from.Name, to.Name, up);
        }
    }
}
