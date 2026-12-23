using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>The three channels an attack can come down.</summary>
public enum Lane
{
    Left = 0,
    Centre = 1,
    Right = 2
}

/// <summary>
/// How much of each channel a player in a given job covers, going forward and
/// going back, and how much of the ball he sees.
///
/// A side's strength in a channel is the sum of what its players put into it,
/// not their average: a fourth forward adds a fourth forward's worth of
/// threat, and the defender he replaced takes his cover with him. That is what
/// makes a shape a real choice. A 4-3-3 has two wingers to send down the
/// flanks; a 5-3-2 has wing-backs to close them, and pays for it in the middle.
/// </summary>
public static class LaneShares
{
    public static readonly Lane[] All = [Lane.Left, Lane.Centre, Lane.Right];

    /// <summary>
    /// The opponent's channel an attack runs into. The sides face each other,
    /// so an attack down one's own left meets the other side's right.
    /// </summary>
    public static Lane Facing(this Lane lane) => lane switch
    {
        Lane.Left => Lane.Right,
        Lane.Right => Lane.Left,
        _ => Lane.Centre
    };

    /// <param name="Attack">Threat put into each channel, indexed by <see cref="Lane"/>.</param>
    /// <param name="Defence">Cover given to each channel.</param>
    /// <param name="Possession">Share in keeping the ball.</param>
    public sealed record Shares(double[] Attack, double[] Defence, double Possession);

    private static readonly Dictionary<PlayerRole, Shares> Table = Build();

    public static Shares For(PlayerRole role) => Table[role];

    private static Dictionary<PlayerRole, Shares> Build()
    {
        var left = new Dictionary<PlayerRole, Shares>
        {
            [PlayerRole.GK] = new([0, 0, 0], [0, 0, 0], 0.10),
            [PlayerRole.CB] = new([0, 0.05, 0], [0.20, 1.00, 0.20], 0.30),
            [PlayerRole.CDM] = new([0, 0.20, 0], [0.15, 0.90, 0.15], 0.90),
            [PlayerRole.CM] = new([0.10, 0.50, 0.10], [0.15, 0.70, 0.15], 1.00),
            [PlayerRole.CAM] = new([0.10, 0.85, 0.10], [0, 0.25, 0], 0.85),
            [PlayerRole.ST] = new([0.10, 1.00, 0.10], [0, 0.10, 0], 0.35),
            [PlayerRole.LB] = new([0.35, 0, 0], [1.00, 0.15, 0], 0.45),
            [PlayerRole.LWB] = new([0.60, 0, 0], [0.75, 0.10, 0], 0.50),
            [PlayerRole.LM] = new([0.70, 0.10, 0], [0.45, 0, 0], 0.60),
            [PlayerRole.LW] = new([1.00, 0.25, 0], [0.15, 0, 0], 0.45),
        };

        // The right side is the left in a mirror.
        var mirrors = new Dictionary<PlayerRole, PlayerRole>
        {
            [PlayerRole.RB] = PlayerRole.LB,
            [PlayerRole.RWB] = PlayerRole.LWB,
            [PlayerRole.RM] = PlayerRole.LM,
            [PlayerRole.RW] = PlayerRole.LW,
        };

        foreach (var (right, from) in mirrors)
        {
            var s = left[from];
            left[right] = new Shares(Mirror(s.Attack), Mirror(s.Defence), s.Possession);
        }

        return left;

        static double[] Mirror(double[] lanes) => [lanes[2], lanes[1], lanes[0]];
    }

    /// <summary>
    /// What a player brings to an attack down a channel. Out wide it is
    /// running and crossing; through the middle it is the finishing touch.
    /// </summary>
    public static double AttackScore(MatchPlayer p, Lane lane) => lane == Lane.Centre
        ? p.Shooting * 0.40 + p.Dribbling * 0.30 + p.Passing * 0.30
        : p.Pace * 0.40 + p.Dribbling * 0.30 + p.Passing * 0.30;

    /// <summary>What a player brings to stopping one.</summary>
    public static double DefenceScore(MatchPlayer p) =>
        p.Defending * 0.60 + p.Physical * 0.25 + p.Pace * 0.15;

    /// <summary>What a player brings to keeping the ball.</summary>
    public static double PossessionScore(MatchPlayer p) =>
        (p.Passing * 2.0 + p.Dribbling) / 3.0;

    /// <summary>Strength in the air, for crosses and set pieces. There is no
    /// heading attribute, so it leans on physique.</summary>
    public static double AerialScore(MatchPlayer p) =>
        p.Physical * 0.70 + p.Shooting * 0.15 + p.Defending * 0.15;
}
