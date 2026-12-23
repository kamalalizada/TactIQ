using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>
/// What each team instruction does to a side, in one place. Every figure is
/// the change for one step away from Normal, so Low is minus it and High is
/// plus it, and a side with every instruction at Normal plays exactly as the
/// engine did before there were instructions.
/// </summary>
public static class InstructionEffects
{
    // Pressing: wins the ball back sooner and disrupts attacks before they
    // form, at the cost of legs and of fouls.
    public const double PressingDefence = 0.04;
    public const double PressingPossession = 0.04;
    public const double PressingStamina = 0.15;
    public const double PressingFouls = 0.20;

    // Tempo: more attacks, made in a hurry; the ball is lost more often.
    public const double TempoAttacks = 0.15;
    public const double TempoChanceQuality = 0.08;
    public const double TempoStamina = 0.08;
    public const double TempoPossession = 0.03;

    // Width: where the attacks go, and how often a flank attack ends in a cross.
    public const double WidthFlanks = 0.30;
    public const double WidthCentre = 0.20;
    public const double WidthCrosses = 0.10;

    // Defensive line: a high line keeps the ball in the other half, but a
    // quick forward in behind gets a better chance against it. A deep line is
    // compact and harder to play through, and gives the ball away.
    /// <summary>Cover gained per step deeper; a high line loses it.</summary>
    public const double LineCompactness = 0.03;
    public const double LinePossession = 0.02;
    public const double LineExposure = 0.10;
    /// <summary>Pace gap, in rating points, over which a high line's exposure doubles.</summary>
    public const double LinePaceScale = 15.0;

    // Directness: forward quickly, so more threat and less of the ball, and
    // the chances that come are scrappier.
    public const double DirectAttack = 0.04;
    public const double DirectPossession = 0.06;
    public const double DirectChanceQuality = 0.05;

    /// <summary>-1, 0 or +1 for Low, Normal or High.</summary>
    public static int Step(InstructionLevel level) => (int)level - 1;

    public static int Pressing(this TeamInstructions i) => Step(i.Pressing);
    public static int Tempo(this TeamInstructions i) => Step(i.Tempo);
    public static int Width(this TeamInstructions i) => Step(i.Width);
    public static int Line(this TeamInstructions i) => Step(i.DefensiveLine);
    public static int Direct(this TeamInstructions i) => Step(i.Directness);
}
