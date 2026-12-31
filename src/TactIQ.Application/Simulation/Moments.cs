using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>What the manager is asked to play.</summary>
public enum MomentKind
{
    /// <summary>One of his players has a clear chance: he aims and strikes it.</summary>
    Shot,

    /// <summary>His side has a penalty: he takes it.</summary>
    Penalty,

    /// <summary>The other side has a penalty: he is the keeper and picks where to dive.</summary>
    PenaltyAgainst,

    /// <summary>A kick of his own in a shoot-out.</summary>
    ShootoutKick,

    /// <summary>A kick of theirs in a shoot-out, with him in goal.</summary>
    ShootoutSave
}

/// <summary>Where a keeper throws himself, and where a penalty taker aims.</summary>
public enum DiveZone
{
    TopLeft,
    BottomLeft,
    Middle,
    TopRight,
    BottomRight
}

/// <summary>
/// The manager's answer to a moment. For a shot: where he aimed, in goal
/// coordinates — <see cref="AimX"/> from -1 at the left post to 1 at the right,
/// <see cref="AimY"/> from 0 on the ground to 1 at the bar — and where he
/// stopped the power bar, 0 to 1. For a kick against him: where he dived.
/// </summary>
public sealed record MomentAnswer(double? AimX = null, double? AimY = null, double? Power = null, DiveZone? Dive = null);

/// <summary>The moment as the page draws it while it waits for the manager.</summary>
public sealed record MomentView(
    Guid Id,
    MomentKind Kind,
    int Minute,
    Guid ShooterId,
    string ShooterName,
    int ShooterNumber,
    Guid? KeeperId,
    string? KeeperName,
    double Chance,
    double PowerTarget,
    double PowerZone,
    int SecondsToAnswer);

/// <summary>
/// How a moment came out, for the page to play back: where the ball went, where
/// the keeper went, and what came of it.
/// </summary>
public sealed record MomentResult(
    Guid Id,
    MomentKind Kind,
    ShotOutcome Outcome,
    double BallX,
    double BallY,
    DiveZone KeeperDive,
    bool Answered,
    Guid ShooterId,
    string ShooterName);

/// <summary>What settling a moment produced: the events of the rest of the move, and how the strike went.</summary>
public sealed record MomentSettled(IReadOnlyList<SimulatedEvent> Events, MomentResult Result);

/// <summary>
/// The rules of a decisive moment (docs/decisions.md, Q33). The engine's own
/// reckoning of the chance stays the starting point: an average strike leaves
/// it where it was, a perfect one lifts a one-on-one from about a third to four
/// in five, a poor one drops it to one in ten. The player's shooting widens the
/// power bar's sweet spot and steadies his aim, so a good finisher is easier to
/// score with; the keeper is beaten by placement and pace.
/// </summary>
public static class MomentRules
{
    /// <summary>Seconds the manager has to answer before the game decides for him.</summary>
    public const int SecondsToAnswer = 10;

    /// <summary>The most moments a match gives the manager; a shoot-out does not count.</summary>
    public const int MaxPerMatch = 6;

    /// <summary>The chance a shot must be worth, before he gets to take it himself.</summary>
    public const double MinimumChance = 0.13;

    /// <summary>Where the power bar's sweet spot sits.</summary>
    public const double PowerTarget = 0.75;

    /// <summary>Log-odds a perfect strike adds to the chance, and a poor one takes away.</summary>
    private const double PerfectLift = 2.0;
    private const double PoorDrop = 1.6;

    /// <summary>
    /// Half the width of the power bar's sweet spot: narrow for a poor
    /// finisher, wide for a good one.
    /// </summary>
    public static double PowerZone(int shooting) =>
        Math.Clamp(0.05 + 0.10 * (shooting - 50) / 45.0, 0.05, 0.15);

    /// <summary>How far, in goal widths, a strike strays from where it was aimed.</summary>
    private static double Spread(int shooting, double powerMiss) =>
        0.06 + 0.22 * (1 - Math.Clamp((shooting - 40) / 55.0, 0, 1)) + 0.12 * powerMiss;

    /// <summary>
    /// Where the ball goes and whether it beats the keeper. <paramref name="chance"/>
    /// is the engine's probability of a goal; the answer moves it.
    /// </summary>
    public static (ShotOutcome Outcome, double X, double Y) Strike(
        double chance, int shooting, MomentAnswer answer, Random random)
    {
        var power = Math.Clamp(answer.Power ?? 0, 0, 1);
        var zone = PowerZone(shooting);
        var miss = Math.Abs(power - PowerTarget) / zone;

        // Outside the sweet spot the strike loses quality fast, and too much
        // of it can lift the ball over the bar.
        var powerQuality = miss <= 1 ? 1 - 0.3 * miss : Math.Max(0, 0.7 - 0.35 * (miss - 1));
        var outside = Math.Max(0, miss - 1);

        var spread = Spread(shooting, Math.Min(1, outside));
        var x = Math.Clamp(answer.AimX ?? 0, -1.3, 1.3) + Normal(random) * spread;
        var y = Math.Clamp(answer.AimY ?? 0.3, 0, 1.3) + Normal(random) * spread * 0.7;

        var overHit = power > PowerTarget + zone && random.NextDouble() < Math.Min(0.85, (power - PowerTarget - zone) * 3);
        if (overHit)
            y = Math.Max(y, 1.05 + random.NextDouble() * 0.2);

        y = Math.Max(0, y);
        if (Math.Abs(x) > 1 || y > 1)
            return (ShotOutcome.Wide, x, y);

        // Into the corners is what beats a keeper; at him is what he saves.
        var placement = Math.Clamp(0.7 * Math.Abs(x) + 0.3 * Math.Abs(2 * y - 1), 0, 1);
        var quality = 0.5 * placement + 0.5 * powerQuality;

        var goal = Lifted(chance, quality);
        return (random.NextDouble() < goal ? ShotOutcome.Goal : ShotOutcome.Saved, x, y);
    }

    /// <summary>The chance after the manager's strike: unchanged at 0.5, up to the perfect lift at 1.</summary>
    public static double Lifted(double chance, double quality)
    {
        var p = Math.Clamp(chance, 0.01, 0.97);
        var shift = quality >= 0.5
            ? (quality - 0.5) * 2 * PerfectLift
            : (quality - 0.5) * 2 * PoorDrop;
        var logit = Math.Log(p / (1 - p)) + shift;
        return 1 / (1 + Math.Exp(-logit));
    }

    /// <summary>
    /// A kick against the manager's keeper. The taker picks a corner more often
    /// than the middle and now and then misses the target; the keeper saves
    /// the kicks he guesses, more of them the better he is.
    /// </summary>
    public static (ShotOutcome Outcome, DiveZone Aim) Save(
        int takerShooting, int keeperGoalkeeping, DiveZone? dive, Random random)
    {
        var aim = TakerAim(random);
        var missChance = Math.Clamp(0.12 - (takerShooting - 70) * 0.003, 0.03, 0.15);
        if (random.NextDouble() < missChance)
            return (ShotOutcome.Wide, aim);

        var guess = dive ?? GuessFor(random);
        var saveChance = guess == aim
            ? Math.Clamp(0.55 + (keeperGoalkeeping - 70) * 0.01, 0.4, 0.8)
            : SameSide(guess, aim)
                ? Math.Clamp(0.25 + (keeperGoalkeeping - 70) * 0.005, 0.15, 0.4)
                : 0;

        return (random.NextDouble() < saveChance ? ShotOutcome.Saved : ShotOutcome.Goal, aim);
    }

    /// <summary>Where a dive goes when the manager does not choose: anywhere, as a keeper guesses.</summary>
    private static DiveZone GuessFor(Random random) => (DiveZone)random.Next(5);

    private static DiveZone TakerAim(Random random)
    {
        var roll = random.NextDouble();
        return roll < 0.21 ? DiveZone.TopLeft
            : roll < 0.42 ? DiveZone.BottomLeft
            : roll < 0.63 ? DiveZone.TopRight
            : roll < 0.84 ? DiveZone.BottomRight
            : DiveZone.Middle;
    }

    private static bool SameSide(DiveZone a, DiveZone b) =>
        Side(a) != 0 && Side(a) == Side(b);

    private static int Side(DiveZone zone) => zone switch
    {
        DiveZone.TopLeft or DiveZone.BottomLeft => -1,
        DiveZone.TopRight or DiveZone.BottomRight => 1,
        _ => 0
    };

    /// <summary>The zone a point in the goal falls in, for the keeper the page draws.</summary>
    public static DiveZone ZoneOf(double x, double y) =>
        Math.Abs(x) < 0.33 ? DiveZone.Middle
        : x < 0 ? (y >= 0.5 ? DiveZone.TopLeft : DiveZone.BottomLeft)
        : (y >= 0.5 ? DiveZone.TopRight : DiveZone.BottomRight);

    /// <summary>A point in a zone, for a kick the page draws.</summary>
    public static (double X, double Y) PointIn(DiveZone zone, Random random)
    {
        var jitter = (random.NextDouble() - 0.5) * 0.2;
        return zone switch
        {
            DiveZone.TopLeft => (-0.75 + jitter, 0.78),
            DiveZone.BottomLeft => (-0.75 + jitter, 0.18),
            DiveZone.TopRight => (0.75 + jitter, 0.78),
            DiveZone.BottomRight => (0.75 + jitter, 0.18),
            _ => (jitter, 0.4)
        };
    }

    /// <summary>The keeper's dive the page shows for a strike that landed at this point.</summary>
    public static DiveZone KeeperDiveFor(ShotOutcome outcome, double x, double y, Random random)
    {
        var landed = ZoneOf(x, y);
        if (outcome == ShotOutcome.Saved)
            return landed;

        // Beaten: mostly the wrong way, sometimes the right way and not far enough.
        return random.NextDouble() < 0.4
            ? landed
            : (DiveZone)random.Next(5);
    }

    /// <summary>
    /// A penalty nobody played: in at the engine's chance, otherwise saved
    /// more often than missed when there is a keeper to save it.
    /// </summary>
    public static ShotOutcome UnplayedPenalty(double chance, bool keeperInGoal, Random random)
    {
        if (random.NextDouble() < chance)
            return ShotOutcome.Goal;
        return keeperInGoal && random.NextDouble() < 0.7 ? ShotOutcome.Saved : ShotOutcome.Wide;
    }

    /// <summary>A point beside or over the goal, for a strike the page draws as a miss.</summary>
    public static (double X, double Y) WidePoint(Random random)
    {
        var side = random.NextDouble() < 0.5 ? -1 : 1;
        return random.NextDouble() < 0.5
            ? (side * (1.08 + random.NextDouble() * 0.15), random.NextDouble() * 0.8)
            : (side * random.NextDouble() * 0.8, 1.08 + random.NextDouble() * 0.15);
    }

    private static double Normal(Random random)
    {
        var u1 = 1.0 - random.NextDouble();
        var u2 = random.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
}

/// <summary>
/// The manager's moments in one match: whether he plays them, how many he has
/// had, and the one waiting for him. Lives on his side only, so a match he is
/// not in never stops.
/// </summary>
public sealed class MomentPolicy
{
    public int Taken { get; set; }
    public int Scored { get; set; }
    public int Faced { get; set; }
    public int Saved { get; set; }

    /// <summary>The penalties of a shoot-out are his whatever the count.</summary>
    public bool InShootout { get; set; }

    internal PendingMoment? Pending { get; set; }

    public bool HasPending => Pending is not null;

    /// <summary>Set while a moment is being resolved, so a shot that follows from it is not stopped again.</summary>
    internal bool Resolving { get; set; }

    internal bool WantsShot(double chance) =>
        !Resolving && Pending is null && Taken + Faced < MomentRules.MaxPerMatch && chance >= MomentRules.MinimumChance;

    internal bool WantsPenalty() =>
        !Resolving && Pending is null && Taken + Faced < MomentRules.MaxPerMatch;
}

/// <summary>A shot the engine has set up and stopped at, waiting for the manager.</summary>
internal sealed class PendingMoment
{
    public Guid Id { get; } = Guid.NewGuid();
    public required MomentKind Kind { get; init; }
    public required int Minute { get; init; }
    public required MatchSide Attacking { get; init; }
    public required MatchSide Defending { get; init; }
    public required MatchPlayer Shooter { get; init; }
    public MatchPlayer? Creator { get; init; }
    public MatchPlayer? Keeper { get; init; }
    public required ShotKind ShotKind { get; init; }
    public required double Chance { get; init; }
    public double ReportedXg { get; init; }
    public double OnTarget { get; init; }
    public bool FromSetPiece { get; init; }
    public required Move Move { get; init; }
    public required int OutcomesBefore { get; init; }

    public MomentView View() => new(
        Id,
        Kind,
        Minute,
        Shooter.Id,
        Shooter.Name,
        Shooter.ShirtNumber,
        Keeper?.Id,
        Keeper?.Name,
        Math.Round(Chance, 2),
        MomentRules.PowerTarget,
        Math.Round(MomentRules.PowerZone(Shooter.Shooting), 3),
        MomentRules.SecondsToAnswer);
}
