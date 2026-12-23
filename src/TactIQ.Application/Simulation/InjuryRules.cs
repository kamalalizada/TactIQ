using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>
/// How players get hurt and how long they are out.
///
/// A hard challenge mostly leaves a knock; a tired body mostly gives way in a
/// muscle. The second is what makes rotation a decision: a manager who keeps
/// sending out the same exhausted eleven loses players to it.
/// </summary>
public static class InjuryRules
{
    /// <summary>The chance a fresh player breaks down in any one minute, with no contact.</summary>
    public const double StrainChancePerMinute = 0.00005;

    /// <summary>Below this stamina the risk starts to climb.</summary>
    public const double StrainRiskFrom = 70;

    /// <summary>Over this many points of stamina the risk climbs to its peak.</summary>
    public const double StrainRiskSpan = 30;

    /// <summary>How many times the fresh risk a spent player runs.</summary>
    public const double StrainRiskPeak = 4;

    /// <summary>A player back from injury plays himself back in: his form starts no higher.</summary>
    public const double ReturnFormCap = 6.0;

    /// <summary>The summer is worth this many weeks of recovery.</summary>
    public const int SummerWeeks = 8;

    /// <summary>The chance of a non-contact injury this minute, at this stamina.</summary>
    public static double StrainChance(double stamina)
    {
        var tiredness = Math.Clamp((StrainRiskFrom - stamina) / StrainRiskSpan, 0, 1);
        return StrainChancePerMinute * (1 + (StrainRiskPeak - 1) * tiredness);
    }

    /// <summary>What a hard challenge leaves behind.</summary>
    public static InjuryKind ContactKind(Random random) => Pick(random.NextDouble(),
        (0.55, InjuryKind.Knock), (0.15, InjuryKind.Muscle), (0.20, InjuryKind.Ligament), (0.10, InjuryKind.Fracture));

    /// <summary>What a tired body gives way with.</summary>
    public static InjuryKind StrainKind(Random random) => Pick(random.NextDouble(),
        (0.75, InjuryKind.Muscle), (0.15, InjuryKind.Ligament), (0.10, InjuryKind.Knock));

    /// <summary>The fewest and most weeks each kind keeps a player out.</summary>
    public static (int Min, int Max) WeeksOut(InjuryKind kind) => kind switch
    {
        InjuryKind.Knock => (1, 2),
        InjuryKind.Muscle => (2, 5),
        InjuryKind.Ligament => (5, 12),
        InjuryKind.Fracture => (8, 16),
        _ => (0, 0)
    };

    public static int Weeks(InjuryKind kind, Random random)
    {
        var (min, max) = WeeksOut(kind);
        return random.Next(min, max + 1);
    }

    /// <summary>The injury as a manager is told it.</summary>
    public static string Describe(InjuryKind kind) => kind switch
    {
        InjuryKind.Knock => "Zərbə",
        InjuryKind.Muscle => "Əzələ zədəsi",
        InjuryKind.Ligament => "Bağ zədəsi",
        InjuryKind.Fracture => "Sınıq",
        _ => "Zədə"
    };

    private static InjuryKind Pick(double roll, params (double Share, InjuryKind Kind)[] table)
    {
        foreach (var (share, kind) in table)
        {
            if (roll < share)
                return kind;
            roll -= share;
        }

        return table[^1].Kind;
    }
}
