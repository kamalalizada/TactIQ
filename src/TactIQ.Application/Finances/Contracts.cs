using TactIQ.Domain.Entities;

namespace TactIQ.Application.Finances;

/// <summary>
/// How long players are signed for, what they ask to stay, and who a computer
/// club keeps when a contract runs out.
/// </summary>
public static class Contracts
{
    public const int LongestContract = 5;

    /// <summary>From this age a player signs for a year at a time.</summary>
    public const int OneYearAge = 34;

    /// <summary>Below this morale a player will not talk about staying.</summary>
    public const int RefusesBelowMorale = 35;

    /// <summary>Below this morale he stays only for more money.</summary>
    public const int WantsMoreBelowMorale = 50;

    public const decimal UnhappyPremium = 1.15m;

    /// <summary>A computer club renews anyone this young whose contract ends.</summary>
    public const int AiKeepsUpToAge = 29;

    /// <summary>
    /// How long a player in the seed data has left. The squads carry no
    /// contract dates, so the length follows age, spread by the name so that a
    /// club's players do not all run out in the same summer, and the same save
    /// always starts the same way.
    /// </summary>
    public static int InitialYears(int age, string name)
    {
        var (low, high) = age switch
        {
            <= 23 => (3, 5),
            <= 29 => (2, 4),
            <= 32 => (1, 2),
            _ => (1, 1)
        };
        return low + (int)(StableHash(name) % (uint)(high - low + 1));
    }

    /// <summary>The length a player signs for when he joins or renews.</summary>
    public static int NewYears(int age) => age switch
    {
        <= 23 => 5,
        <= 27 => 4,
        <= 30 => 3,
        < OneYearAge => 2,
        _ => 1
    };

    /// <summary>The most years a player of this age will sign for.</summary>
    public static int MaxYears(int age) => age >= OneYearAge ? 1 : LongestContract;

    /// <summary>A new contract at a club in this country: the going wage, for the usual length.</summary>
    public static void Sign(Player player, string? country)
    {
        player.Wage = Wages.WeeklyFor(player, country);
        player.ContractYears = NewYears(player.Age);
    }

    /// <summary>
    /// Whether he will discuss a new contract at all: not while he is unhappy,
    /// nor while he has asked to leave.
    /// </summary>
    public static bool WillTalk(Player player) =>
        player.Morale >= RefusesBelowMorale && !player.HasRequestedTransfer;

    /// <summary>The weekly wage he asks to stay.</summary>
    public static decimal Demand(Player player, string? country)
    {
        var wage = Wages.WeeklyFor(player, country);
        if (player.Morale < WantsMoreBelowMorale)
            wage = Math.Round(wage * UnhappyPremium / 500m) * 500m;
        return wage;
    }

    /// <summary>
    /// Whether a computer club renews a player whose contract has run out: a
    /// starter, or anyone young enough to have years ahead of him.
    /// </summary>
    public static bool AiKeeps(Player player) =>
        player.IsStarter || player.Age <= AiKeepsUpToAge;

    /// <summary>FNV-1a: string.GetHashCode differs from one run to the next.</summary>
    private static uint StableHash(string text)
    {
        var hash = 2166136261u;
        foreach (var c in text)
        {
            hash ^= c;
            hash *= 16777619u;
        }
        return hash;
    }
}
