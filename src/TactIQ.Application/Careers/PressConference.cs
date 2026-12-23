using TactIQ.Application.Simulation;

namespace TactIQ.Application.Careers;

/// <summary>What the manager says to the press after a match.</summary>
public enum PressAnswer
{
    /// <summary>Praise the players.</summary>
    Praise = 0,

    /// <summary>Criticise the players who let the side down.</summary>
    Criticise = 1,

    /// <summary>Blame the referee. Only after a match not won.</summary>
    BlameReferee = 2,
}

/// <summary>
/// After each match the manager's club plays he may face the press once. What
/// he says moves the morale of the players who played, a little, and the board
/// hears it too. No answer is right every time: praise after a win lifts the
/// dressing room, after a heavy defeat it rings hollow; criticism stings the
/// players who played badly and is wasted on a side that won; blaming the
/// referee shields the players but embarrasses the board.
/// </summary>
public static class PressConference
{
    /// <summary>A rating below this is a poor game; from <see cref="GoodRating"/> a good one.</summary>
    public const double PoorRating = 6.5;
    public const double GoodRating = 7.0;

    /// <summary>A defeat by this many goals or more is a heavy one.</summary>
    public const int HeavyDefeat = 3;

    public enum Outcome { Win, Draw, Defeat }

    /// <summary>One player who played, with his match rating if he was on long enough to get one.</summary>
    public readonly record struct Played(Guid PlayerId, double? Rating);

    /// <summary>What an answer does: a morale change per player, a change in the board's confidence, and what the papers make of it.</summary>
    public sealed record Effect(IReadOnlyDictionary<Guid, int> Morale, int Confidence, string Message);

    public static Outcome OutcomeOf(int goalsFor, int goalsAgainst) =>
        goalsFor > goalsAgainst ? Outcome.Win
        : goalsFor == goalsAgainst ? Outcome.Draw
        : Outcome.Defeat;

    /// <summary>The answers he may give after this result.</summary>
    public static IReadOnlyList<PressAnswer> Options(Outcome outcome) =>
        outcome == Outcome.Win
            ? [PressAnswer.Praise, PressAnswer.Criticise]
            : [PressAnswer.Praise, PressAnswer.Criticise, PressAnswer.BlameReferee];

    public static string Label(PressAnswer answer) => answer switch
    {
        PressAnswer.Praise => "Oyunçuları təriflə",
        PressAnswer.Criticise => "Zəif oynayanları tənqid et",
        PressAnswer.BlameReferee => "Hakimi günahlandır",
        _ => throw new ArgumentOutOfRangeException(nameof(answer)),
    };

    /// <summary>A hint of what the answer will do after this result, shown before he picks it.</summary>
    public static string Hint(PressAnswer answer, Outcome outcome, int margin) => answer switch
    {
        PressAnswer.Praise when outcome == Outcome.Defeat && margin >= HeavyDefeat =>
            "Ağır məğlubiyyətdən sonra tərif boş səslənər; idarə heyəti də bəyənməz.",
        PressAnswer.Praise => "Meydana çıxan oyunçuların əhvalı yüksələr.",
        PressAnswer.Criticise when outcome == Outcome.Win =>
            "Qələbədən sonra tənqid ədalətsiz görünər: hamının əhvalı düşər.",
        PressAnswer.Criticise =>
            "Zəif oynayanların əhvalı düşər, yaxşı oynayanlar qiymətləndirildiyini hiss edər. İdarə heyəti tələbkarlığı bəyənər.",
        PressAnswer.BlameReferee =>
            "Oyunçular müdafiə olunduğunu hiss edər, amma idarə heyəti utanar.",
        _ => throw new ArgumentOutOfRangeException(nameof(answer)),
    };

    /// <summary>What the answer does after this result. <paramref name="margin"/> is the goal difference against him, zero or more.</summary>
    public static Effect Answer(PressAnswer answer, Outcome outcome, int margin, IReadOnlyList<Played> played)
    {
        if (!Options(outcome).Contains(answer))
            throw new InvalidOperationException("Qələbədən sonra hakimi günahlandırmaq olmaz.");

        var morale = new Dictionary<Guid, int>();

        switch (answer)
        {
            case PressAnswer.Praise:
            {
                var hollow = outcome == Outcome.Defeat && margin >= HeavyDefeat;
                var lift = hollow ? 0 : outcome switch { Outcome.Win => 3, Outcome.Draw => 2, _ => 1 };
                foreach (var p in played)
                    morale[p.PlayerId] = lift;

                return new Effect(morale, hollow ? -2 : 0, hollow
                    ? "Ağır məğlubiyyətdən sonra oyunçuları tərifləməyiniz qəzetlərdə tənqid olundu. Oyunçular buna inanmadı, idarə heyəti də narazıdır."
                    : outcome == Outcome.Win
                        ? "Tərifiniz soyunub-geyinmə otağında sevinclə qarşılandı."
                        : "Oyunçular onlara arxa durduğunuzu gördü.");
            }

            case PressAnswer.Criticise:
            {
                if (outcome == Outcome.Win)
                {
                    foreach (var p in played)
                        morale[p.PlayerId] = -2;

                    return new Effect(morale, 0,
                        "Qələbədən sonra tənqidiniz oyunçuları təəccübləndirdi və əhvallarını korladı.");
                }

                foreach (var p in played)
                {
                    if (p.Rating is { } r && r < PoorRating)
                        morale[p.PlayerId] = -4;
                    else if (p.Rating is { } g && g >= GoodRating)
                        morale[p.PlayerId] = 1;
                }

                var poor = played.Count(p => p.Rating is { } r && r < PoorRating);
                return new Effect(morale, 1, poor == 0
                    ? "Tənqidiniz konkret oyunçuya toxunmadı; idarə heyəti tələbkarlığınızı bəyəndi."
                    : $"{poor} oyunçu tənqidinizdən incidi. İdarə heyəti tələbkarlığınızı bəyəndi.");
            }

            case PressAnswer.BlameReferee:
            {
                foreach (var p in played)
                    morale[p.PlayerId] = 2;

                return new Effect(morale, -2,
                    "Hakimə sözləriniz oyunçuları ruhlandırdı, amma idarə heyəti klubun adına görə narahatdır.");
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(answer));
        }
    }

    /// <summary>The players of one club who played in a match, from its statistics.</summary>
    public static IReadOnlyList<Played> PlayedFor(MatchStatistics? statistics, Guid teamId) =>
        statistics is null
            ? []
            : statistics.Players
                .Where(p => p.TeamId == teamId && p.Minutes > 0)
                .Select(p => new Played(p.PlayerId, p.Rating))
                .ToList();
}
