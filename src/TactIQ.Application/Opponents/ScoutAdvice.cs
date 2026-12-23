using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Opponents;

/// <summary>
/// One change to the manager's instructions the scout suggests for the match.
/// <paramref name="Instruction"/> names the instruction as the client does
/// ("width", "defensiveLine", ...). The figures are the scout's trial matches:
/// average goals for and against and points a match, with the change and with
/// the instructions as they stand.
/// </summary>
public record ScoutAdviceDto(
    string Text,
    string Instruction,
    InstructionLevel Level,
    double GoalsFor,
    double GoalsAgainst,
    double Points,
    double CurrentGoalsFor,
    double CurrentGoalsAgainst,
    double CurrentPoints);

/// <summary>
/// The scout plays the coming match in the engine itself, many times over, as
/// it stands and with each instruction moved one way or the other, and
/// suggests the changes that do clearly better. Nothing is reasoned about the
/// engine from outside: whatever it rewards against this opponent is what the
/// scout finds, so the advice cannot drift from the game.
///
/// The opponent is set up by its computer manager, as on the day. Every
/// setting is played with the same run of chance (the same seed), so the
/// difference between two settings is the setting and not the luck.
/// </summary>
public static class ScoutAdvice
{
    /// <summary>Trial matches for each setting.</summary>
    public const int Trials = 150;

    /// <summary>Points a match a change must add before the scout suggests it.</summary>
    public const double PointsEdge = 0.10;

    /// <summary>The most suggestions shown, best first.</summary>
    public const int MaxAdvice = 2;

    private sealed record Knob(
        string Key,
        string Label,
        string[] Levels,
        Func<TeamInstructions, InstructionLevel> Get,
        Action<TeamInstructions, InstructionLevel> Set);

    private static readonly Knob[] Knobs =
    [
        new("pressing", "Presinq", ["Aşağı", "Orta", "Yüksək"], i => i.Pressing, (i, l) => i.Pressing = l),
        new("tempo", "Temp", ["Yavaş", "Normal", "Sürətli"], i => i.Tempo, (i, l) => i.Tempo = l),
        new("width", "Oyunun eni", ["Dar", "Normal", "Geniş"], i => i.Width, (i, l) => i.Width = l),
        new("defensiveLine", "Müdafiə xətti", ["Dərin", "Normal", "Yüksək"], i => i.DefensiveLine, (i, l) => i.DefensiveLine = l),
        new("directness", "Ötürmə", ["Qısa", "Qarışıq", "Birbaşa"], i => i.Directness, (i, l) => i.Directness = l),
    ];

    private sealed record Outcome(double For, double Against, double Points);

    public static List<ScoutAdviceDto> Advise(Team own, Team opponent, bool userIsHome, int seed, int trials = Trials)
    {
        var current = (own.Instructions ?? new TeamInstructions()).Copy();
        var now = Play(own, opponent, userIsHome, current, seed, trials);

        var found = new List<(ScoutAdviceDto Advice, double Gain)>();
        foreach (var knob in Knobs)
        {
            var best = Enum.GetValues<InstructionLevel>()
                .Where(level => level != knob.Get(current))
                .Select(level =>
                {
                    var trial = current.Copy();
                    knob.Set(trial, level);
                    return (Level: level, Outcome: Play(own, opponent, userIsHome, trial, seed, trials));
                })
                .OrderByDescending(t => t.Outcome.Points)
                .ThenByDescending(t => t.Outcome.For - t.Outcome.Against)
                .First();

            var gain = best.Outcome.Points - now.Points;
            if (gain < PointsEdge)
                continue;

            var text =
                $"{knob.Label}: \"{knob.Levels[(int)best.Level]}\" edin. Skaut bu matçı {trials} dəfə oynadı: " +
                $"belə orta hesab {best.Outcome.For:0.0}–{best.Outcome.Against:0.0}, matç başına {best.Outcome.Points:0.00} xal; " +
                $"indiki \"{knob.Levels[(int)knob.Get(current)]}\" ilə {now.For:0.0}–{now.Against:0.0}, {now.Points:0.00} xal.";

            found.Add((new ScoutAdviceDto(
                text, knob.Key, best.Level,
                Round(best.Outcome.For), Round(best.Outcome.Against), Round(best.Outcome.Points),
                Round(now.For), Round(now.Against), Round(now.Points)), gain));
        }

        return found.OrderByDescending(f => f.Gain).Take(MaxAdvice).Select(f => f.Advice).ToList();
    }

    /// <summary>The match played <paramref name="trials"/> times with the manager's side set as given.</summary>
    private static Outcome Play(
        Team own, Team opponent, bool userIsHome, TeamInstructions instructions, int seed, int trials)
    {
        var engine = new MatchEngine(new Random(seed));
        double scored = 0, conceded = 0, points = 0;

        for (var i = 0; i < trials; i++)
        {
            var user = engine.CreateSide(own, userIsHome, TacticalStyle.Balanced);
            var them = engine.CreateSide(opponent, !userIsHome, TacticalStyle.Balanced);
            user.Instructions = instructions.Copy();
            engine.HandToComputer(them, user);

            var (home, away) = userIsHome ? (user, them) : (them, user);
            for (var minute = 1; minute <= EngineConstants.RegularTimeMinutes; minute++)
                engine.PlayMinute(home, away, minute);

            scored += user.Goals;
            conceded += them.Goals;
            points += user.Goals > them.Goals ? 3 : user.Goals == them.Goals ? 1 : 0;
        }

        return new Outcome(scored / trials, conceded / trials, points / trials);
    }

    private static double Round(double value) => Math.Round(value, 2);
}
