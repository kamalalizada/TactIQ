using TactIQ.Domain.Enums;

namespace TactIQ.Application.DomesticCups;

/// <summary>
/// The shape of a country's cup: which rounds it has, who plays in the first
/// of them, and when each is played. Every tie is a single match; a draw goes
/// to penalties.
/// </summary>
public static class DomesticCupFormat
{
    /// <summary>Cup ties are midweek, on the day the Champions League's second night would be.</summary>
    public const int Day = 3;

    /// <summary>Each country's cup, as it is known at home.</summary>
    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["England"] = "FA Cup",
        ["Spain"] = "Copa del Rey",
        ["Italy"] = "Coppa Italia",
        ["Germany"] = "DFB-Pokal",
        ["France"] = "Coupe de France",
        ["Netherlands"] = "KNVB Beker",
        ["Portugal"] = "Taca de Portugal",
        ["Turkey"] = "Turkiye Kupasi",
        ["Belgium"] = "Belgian Cup",
        ["Scotland"] = "Scottish Cup",
        ["Austria"] = "OFB Cup",
        ["Switzerland"] = "Swiss Cup",
        ["Denmark"] = "DBU Pokalen"
    };

    public static string NameOf(string country) =>
        Names.TryGetValue(country, out var name) ? name : $"{country} Cup";

    /// <summary>The largest power of two no greater than the field.</summary>
    public static int MainField(int entrants)
    {
        if (entrants < 2)
            throw new ArgumentOutOfRangeException(nameof(entrants), entrants, "A cup needs at least two clubs.");

        var size = 1;
        while (size * 2 <= entrants)
            size *= 2;
        return size;
    }

    /// <summary>
    /// How many first-round ties bring the field down to the main draw. With
    /// 20 clubs that is four ties between the eight weakest; with 16, none.
    /// </summary>
    public static int FirstRoundTies(int entrants) => entrants - MainField(entrants);

    /// <summary>The rounds the cup is played over, in order.</summary>
    public static IReadOnlyList<CupRound> Rounds(int entrants)
    {
        var rounds = new List<CupRound>();
        if (FirstRoundTies(entrants) > 0)
            rounds.Add(CupRound.FirstRound);

        var size = MainField(entrants);
        if (size >= 32) rounds.Add(CupRound.RoundOf32);
        if (size >= 16) rounds.Add(CupRound.RoundOf16);
        if (size >= 8) rounds.Add(CupRound.QuarterFinal);
        if (size >= 4) rounds.Add(CupRound.SemiFinal);
        rounds.Add(CupRound.Final);
        return rounds;
    }

    /// <summary>The round after this one, or null after the final.</summary>
    public static CupRound? After(CupRound round, int entrants)
    {
        var rounds = Rounds(entrants);
        var index = rounds.ToList().IndexOf(round);
        return index >= 0 && index + 1 < rounds.Count ? rounds[index + 1] : null;
    }

    /// <summary>
    /// The week a round is played. Every one falls in a week with no European
    /// night: the league phase takes the odd weeks from 3 to 17 and the
    /// knockouts the closing weeks, so the cup takes even weeks early on, a
    /// semi-final eighteen weeks from the end and the final the week before
    /// the European finals. A season too short for that calendar spreads the
    /// rounds evenly over it instead.
    /// </summary>
    public static int Week(CupRound round, int entrants, int seasonLength)
    {
        if (seasonLength < FullCalendar)
        {
            var rounds = Rounds(entrants).ToList();
            var index = rounds.IndexOf(round);
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(round), round, "Not a round of this cup.");
            return Math.Max(1, (int)Math.Round((index + 1) * (double)seasonLength / rounds.Count));
        }

        return FullWeek(round, seasonLength);
    }

    /// <summary>The shortest season the fixed calendar fits in.</summary>
    public const int FullCalendar = 30;

    private static int FullWeek(CupRound round, int seasonLength) => round switch
    {
        CupRound.FirstRound => 4,
        CupRound.RoundOf32 => 6,
        CupRound.RoundOf16 => 8,
        CupRound.QuarterFinal => 14,
        CupRound.SemiFinal => seasonLength - 18,
        CupRound.Final => seasonLength - 1,
        _ => throw new ArgumentOutOfRangeException(nameof(round), round, "Not a domestic cup round.")
    };
}
