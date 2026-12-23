using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Careers;

/// <summary>
/// The manager can ask the board for money to spend on players, once in each
/// half of the season. A board that trusts him and a club that is not in debt
/// will find some; a board that does not says no and thinks a little less of
/// him for asking. Either way the answer costs him something, so asking is a
/// choice and not a habit.
/// </summary>
public static class BoardBudget
{
    /// <summary>Below this confidence the board will not give him money.</summary>
    public const int MinConfidence = 60;

    /// <summary>From this confidence the board is generous.</summary>
    public const int GenerousFrom = 80;

    /// <summary>Weeks of the club's income the board puts in: generous, and otherwise.</summary>
    public const int GenerousWeeks = 10;
    public const int ModestWeeks = 5;

    /// <summary>What a granted request costs in confidence: the board now expects a return on it.</summary>
    public const int GrantedCost = 2;

    /// <summary>What a refused one costs: the board thinks he asked out of turn.</summary>
    public const int RefusedCost = 5;

    public readonly record struct Answer(bool Granted, decimal Amount, int ConfidenceChange, string Message);

    /// <summary>Which half of which season a week falls in, so one request is allowed in each.</summary>
    public static int HalfOf(int year, int week, int totalWeeks) =>
        year * 2 + (week < TransferWindowRules.WinterOpensAt(totalWeeks) ? 0 : 1);

    /// <summary>Why he cannot ask now, or null if he can.</summary>
    public static string? WhyNot(Season season, int totalWeeks) =>
        season.UserTeamId is null ? "Klubunuz yoxdur."
        : season.BudgetAskedHalf == HalfOf(season.Year, season.CurrentWeek, totalWeeks)
            ? "Mövsümün bu yarısında artıq büdcə istəmisiniz."
        : null;

    /// <summary>What the board says to a request from a club with this much in the bank.</summary>
    public static Answer Decide(int confidence, decimal budget, decimal weeklyIncome)
    {
        if (budget < 0)
            return new Answer(false, 0m, 0, "Klubun büdcəsi mənfidədir: idarə heyəti əlavə pul ayırmır.");

        if (confidence < MinConfidence)
            return new Answer(false, 0m, -RefusedCost,
                "İdarə heyəti nəticələrdən razı deyil və əlavə pul ayırmır. İstəyiniz etimadı bir az azaltdı.");

        var weeks = confidence >= GenerousFrom ? GenerousWeeks : ModestWeeks;
        var amount = Math.Round(weeklyIncome * weeks / 100_000m) * 100_000m;

        return new Answer(true, amount, -GrantedCost,
            confidence >= GenerousFrom
                ? "İdarə heyəti sizə güvənir və transfer üçün səxavətlə pul ayırdı."
                : "İdarə heyəti transfer üçün bir qədər pul ayırdı, amma bunun qarşılığını gözləyir.");
    }
}
