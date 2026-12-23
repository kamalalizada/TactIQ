namespace TactIQ.Application.Simulation;

/// <summary>
/// A player's form and morale: what his recent matches have done to him, and
/// what they do to the next one. Every number that decides either lives here,
/// so the whole effect can be tuned, or switched off, in one place.
/// </summary>
public static class PlayerSpirit
{
    // Form: a weighted mean of match ratings. Each new rating carries 30% of
    // the weight, so roughly the last five matches still show.
    public const double NeutralForm = 6.5;
    public const double FormWeight = 0.3;

    // Morale, 0–100. A player settles back towards the neutral mark over time.
    public const int NeutralMorale = 65;
    public const int WinMorale = 3;
    public const int LossMorale = -3;
    public const double MoralePerRatingPoint = 4.0;
    public const int BenchedKeyPlayerMorale = -4;
    public const int BenchedRotationMorale = -1;
    public const double WeeklyMoraleReturn = 0.10;

    /// <summary>A squad's best eleven expect to play; the next seven hope to.</summary>
    public const int KeyPlayers = 11;
    public const int RotationPlayers = 18;

    // What it does on the pitch: at most 5% either way.
    public const double FormEffect = 0.02;
    public const double MoraleEffect = 0.02;
    public const double MoraleEffectSpan = 35.0;
    public const double MaxEffect = 0.05;

    /// <summary>Below this a computer manager drops a starter for an in-form deputy.</summary>
    public const double PoorForm = 5.9;
    public const double GoodForm = 7.0;

    /// <summary>
    /// What form and morale add to, or take from, every attribute the engine
    /// reads: 1.0 for a player at the neutral mark.
    /// </summary>
    public static double Factor(double form, int morale)
    {
        var effect = (form - NeutralForm) * FormEffect
            + (morale - NeutralMorale) / MoraleEffectSpan * MoraleEffect;
        return 1.0 + Math.Clamp(effect, -MaxEffect, MaxEffect);
    }

    /// <summary>Folds one match rating into a player's form.</summary>
    public static double NextForm(double form, double rating) =>
        Math.Round(form + FormWeight * (rating - form), 2);

    /// <summary>
    /// How a match he played moved a player's morale: the result, and how well
    /// he played in it.
    /// </summary>
    public static int MoraleAfterPlaying(int goalDifference, double? rating)
    {
        var change = goalDifference > 0 ? WinMorale : goalDifference < 0 ? LossMorale : 0;
        if (rating is { } r)
            change += (int)Math.Round((r - NeutralForm) * MoralePerRatingPoint);
        return change;
    }

    /// <summary>
    /// How sitting out a match he was fit for moved a player's morale, by where
    /// he stands in his squad's pecking order (0 is the best).
    /// </summary>
    public static int MoraleAfterSittingOut(int rank) =>
        rank < KeyPlayers ? BenchedKeyPlayerMorale
        : rank < RotationPlayers ? BenchedRotationMorale
        : 0;

    /// <summary>A week's drift back towards the neutral mark.</summary>
    public static int MoraleAfterWeek(int morale) =>
        (int)Math.Round(morale + (NeutralMorale - morale) * WeeklyMoraleReturn);

    /// <summary>A new season: form starts again, morale settles halfway.</summary>
    public static (double Form, int Morale) NewSeason(int morale) =>
        (NeutralForm, (int)Math.Round((morale + NeutralMorale) / 2.0));

    public static int ClampMorale(int morale) => Math.Clamp(morale, 0, 100);
}
