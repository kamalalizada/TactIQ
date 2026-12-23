using TactIQ.Domain.Enums;

namespace TactIQ.Application.Finances;

/// <summary>
/// What a home match takes at the gate. A quarter of a club's income comes
/// through the turnstiles rather than every week: over a league season at an
/// ordinary crowd it adds up to the same money, but a winning side fills its
/// ground, a big visitor fills it further, and a European night pays more.
/// Cup and European home matches are on top, as they are in life.
/// </summary>
public static class Gate
{
    /// <summary>Share of a club's income taken at the gate instead of weekly.</summary>
    public const decimal Share = 0.25m;

    /// <summary>The crowd an ordinary match draws, as a share of a full house.</summary>
    public const double ExpectedFill = 0.85;

    public const double LowestFill = 0.55;

    /// <summary>Fill gained or lost for each league point a game above or below the average side.</summary>
    public const double FillPerPoint = 0.10;

    /// <summary>Points a game of an average side: a win, a draw and a loss in every three, near enough.</summary>
    public const double AveragePointsPerGame = 1.35;

    /// <summary>Rating edge of the visitors over the home eleven that brings out the crowd.</summary>
    public const double BigVisitorGap = 3.0;
    public const double BigVisitorFill = 0.08;

    /// <summary>
    /// The part of the income still paid every week: not the gate's share,
    /// and not the sponsor's, which comes through its deal.
    /// </summary>
    public static decimal Weekly(decimal weeklyIncome) => weeklyIncome * (1 - Share - Sponsorship.WeeklyShare);

    /// <summary>
    /// A full house at a home league match: sized so that a season of home
    /// league matches at the expected crowd takes the share the week no
    /// longer pays.
    /// </summary>
    public static decimal FullHouse(decimal weeklyIncome, int leagueTeams, int seasonWeeks) =>
        leagueTeams < 2
            ? 0m
            : weeklyIncome * Share * seasonWeeks / (leagueTeams - 1) / (decimal)ExpectedFill;

    /// <summary>
    /// How full the ground is: the expected crowd, more for a side winning
    /// its league matches and fewer for one losing them, more again when a
    /// stronger side visits.
    /// </summary>
    public static double Fill(double? homePointsPerGame, double homeStrength, double awayStrength)
    {
        var fill = ExpectedFill;
        if (homePointsPerGame is { } ppg)
            fill += FillPerPoint * (ppg - AveragePointsPerGame);
        if (awayStrength - homeStrength >= BigVisitorGap)
            fill += BigVisitorFill;
        return Math.Clamp(fill, LowestFill, 1.0);
    }

    /// <summary>A European night is dearer than a league match; the rest are priced alike.</summary>
    public static decimal Pricing(CompetitionKind kind) => kind switch
    {
        CompetitionKind.ChampionsLeague => 1.25m,
        CompetitionKind.EuropaLeague => 1.1m,
        CompetitionKind.PromotionPlayoff => 1.1m,
        _ => 1.0m
    };

    /// <summary>The takings, to the nearest thousand.</summary>
    public static decimal Receipts(decimal fullHouse, double fill, CompetitionKind kind) =>
        Math.Round(fullHouse * (decimal)fill * Pricing(kind) / 1_000m) * 1_000m;
}
