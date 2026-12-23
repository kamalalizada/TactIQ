using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>
/// The line the live feed gives when a computer manager changes his side's
/// approach during a match, so the manager facing him can answer it. Fixed
/// wording, with no random choice, so writing it leaves the match's chances
/// as they were.
/// </summary>
public static class TacticNote
{
    private static readonly (Func<TeamInstructions, InstructionLevel> Of, string Up, string Down, string Back)[] Knobs =
    [
        (i => i.Pressing, "presinqi artırdı", "presinqi azaltdı", "presinqi adi səviyyəyə qaytardı"),
        (i => i.Tempo, "tempi artırdı", "tempi saldı", "tempi adi səviyyəyə qaytardı"),
        (i => i.DefensiveLine, "müdafiə xəttini qaldırdı", "müdafiə xəttini geri çəkdi", "müdafiə xəttini adi yerinə qaytardı"),
        (i => i.Width, "oyunu genişləndirdi", "oyunu daraltdı", "oyunun enini adi səviyyəyə qaytardı"),
        (i => i.Directness, "uzun ötürmələrə keçdi", "qısa ötürmələrə keçdi", "ötürmələri adi səviyyəyə qaytardı")
    ];

    /// <summary>Null when nothing about the side's approach changed.</summary>
    public static string? Describe(
        string team, TacticalStyle styleBefore, TacticalStyle styleAfter, TeamInstructions before, TeamInstructions after)
    {
        var parts = new List<string>();

        if (styleAfter != styleBefore)
            parts.Add(styleAfter switch
            {
                TacticalStyle.Attacking => "hücuma keçdi",
                TacticalStyle.Defensive => "geri çəkilib hesabı qorumağa keçdi",
                _ => "oyunu tarazlaşdırdı"
            });

        var moved = Knobs
            .Where(k => k.Of(before) != k.Of(after))
            .Select(k => k.Of(after) == InstructionLevel.Normal ? k.Back : k.Of(after) > k.Of(before) ? k.Up : k.Down)
            .ToList();
        if (moved.Count > 0)
            parts.Add(string.Join(", ", moved));

        return parts.Count == 0 ? null : $"Taktika ({team}): {string.Join("; ", parts)}.";
    }
}
