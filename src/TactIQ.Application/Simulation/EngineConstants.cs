namespace TactIQ.Application.Simulation;

/// <summary>
/// Every number the match engine is tuned by. The targets are averages from
/// Europe's top leagues — about 2.8 goals, 25 shots, 10 corners, 22 fouls,
/// 4 bookings and 0.3 penalties a match — and <c>EngineRealismTests</c> plays
/// a full season with the real squads to hold the engine to them.
/// </summary>
public static class EngineConstants
{
    public const double HomeAdvantage = 1.07;

    /// <summary>A home crowd helps a side keep the ball a little, far less than
    /// it lifts the attack.</summary>
    public const double HomePossessionBoost = 1.015;

    /// <summary>How far a side's rating drifts on the day, in per cent. Kept well
    /// below the gap between good and poor squads, or results stop tracking quality.</summary>
    public const double FormSwing = 4.0;

    public const int RegularTimeMinutes = 90;

    public const double DefensiveAttackPenalty = 0.88;
    public const double DefensiveDefenseBonus = 1.12;
    public const double AttackingAttackBonus = 1.12;
    public const double AttackingDefensePenalty = 0.88;

    // ---- Open play ------------------------------------------------------------

    /// <summary>Attacking moves in a match, both sides together.</summary>
    public const double BaseAttacksPerMatch = 100.0;

    /// <summary>How sharply a stronger channel wins its duel. The sums of the
    /// two sides are raised to this power before they are compared.</summary>
    public const double LaneDuelExponent = 2.5;

    /// <summary>
    /// How good a chance is, by the channel it was made in. A flank attack is
    /// harder to turn into a chance but its crosses and cut-backs find a box
    /// pulled out of shape; a central one is easier to get going and meets a
    /// crowded box. Set so that, between even sides, an attack is worth about
    /// as much down either flank as through the middle: then no width is right
    /// by default, and the opponent's weak channel decides it. (Measured over
    /// thousands of matches: narrow is best against a weak centre, wide
    /// against a weak flank, and the three are level between even sides.)
    /// </summary>
    public const double CentreChanceQuality = 0.68;

    /// <inheritdoc cref="CentreChanceQuality"/>
    public const double FlankChanceQuality = 1.20;

    /// <summary>How sharply the better passing side keeps the ball.</summary>
    public const double PossessionExponent = 3.5;

    /// <summary>Share of won duels that become a shot.</summary>
    public const double BaseChanceConversion = 0.80;

    /// <summary>Share of chances made down a flank that are crossed in.</summary>
    public const double CrossShare = 0.55;

    /// <summary>Shots that come from nobody's pass: a loose ball, a solo run.</summary>
    public const double UnassistedShare = 0.30;

    public const double OwnGoalPerCross = 0.006;

    // ---- Shooting -------------------------------------------------------------

    public const double OpenPlayXg = 0.52;
    public const double HeaderXg = 0.36;
    public const double FreeKickXg = 0.14;

    /// <summary>How much of a chance a perfect keeper takes away.</summary>
    public const double KeeperShare = 0.75;

    /// <summary>Spread of chance quality; most chances poor, a few very good.</summary>
    public const double ChanceQualitySpread = 0.9;

    /// <summary>Open play shots charged down before they reach goal.</summary>
    public const double BlockChance = 0.25;

    public const double OnTargetBase = 0.11;
    public const double OnTargetSkill = 0.45;

    // ---- Set pieces -----------------------------------------------------------

    public const double CornerFromWideDefending = 0.16;
    public const double CornerFromCentralDefending = 0.07;
    public const double CornerFromBlock = 0.40;
    public const double CornerFromSave = 0.30;

    /// <summary>Share of corners that bring a header, between evenly matched sides.</summary>
    public const double CornerShotChance = 0.50;

    /// <summary>How much a keeper coming for the ball counts against the attackers.</summary>
    public const double KeeperClaimWeight = 0.15;

    /// <summary>Fouls given in the box.</summary>
    public const double PenaltyFromFoul = 0.013;

    /// <summary>Fouls close enough to goal to be a set piece.</summary>
    public const double DangerousFreeKickFromFoul = 0.12;

    public const double DirectFreeKickShare = 0.35;
    public const double CrossedFreeKickShotChance = 0.30;

    public const double PenaltyConversion = 0.77;
    public const double PenaltyTakerWeight = 0.30;
    public const double PenaltyKeeperWeight = 0.20;

    // ---- Fouls and cards ------------------------------------------------------

    /// <summary>Attacking moves broken up by a foul.</summary>
    public const double FoulChancePerAttack = 0.22;

    public const double YellowFromFoul = 0.19;
    public const double StraightRedFromFoul = 0.004;

    /// <summary>Odds a booked player commits the foul that gets him sent off.</summary>
    public const double SecondYellowChance = 0.25;

    /// <summary>
    /// Odds a foul hurts the man fouled. With the strains of tired legs this
    /// gives about 0.4 time-loss injuries a match, two sides together, which is
    /// what studies of top-flight football count.
    /// </summary>
    public const double InjuryChancePerFoul = 0.012;

    /// <summary>Yellow cards in a season before a one-match ban.</summary>
    public const int YellowCardsForBan = 5;

    public const int MatchesBannedForRedCard = 1;

    // ---- Fitness --------------------------------------------------------------

    /// <summary>Stamina points a player burns per minute on the pitch.</summary>
    public const double StaminaPerMinute = 0.55;

    /// <summary>
    /// The share of the condition a player is missing that a day's rest gives
    /// back. Recovery is quick when he is spent and slow near full: a week
    /// restores three quarters of what is gone, so an unrotated eleven playing
    /// once a week settles a little short of fresh, and one playing twice a
    /// week settles around two thirds unless its manager rotates.
    /// </summary>
    /// <remarks>Read through <c>ClubStaff.RecoveryPerDay</c>, which raises it for a better fitness coach.</remarks>
    public const double ConditionRecoveryPerDay = 0.18;
}
