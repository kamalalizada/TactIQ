using TactIQ.Domain.Entities;

namespace TactIQ.Application.Live;

/// <summary>One of the manager's moments, as it touched the man in it.</summary>
/// <param name="PlayerId">The taker of his own strike, or his keeper for a kick against him.</param>
/// <param name="Good">A goal from his strike, or a kick against him kept out.</param>
public sealed record MomentMark(Guid PlayerId, bool Good);

/// <summary>
/// What a decisive moment leaves with the player in it (docs/decisions.md,
/// Q33): the man who scored, or the keeper who saved, feels a little better
/// and is in a little better form; the one who missed, or was beaten, a little
/// worse. Only moments the manager played count: one the game played for him
/// is any other chance. Applied after the match's own aftermath, so it nudges
/// the form the match left rather than being overwritten by it.
/// </summary>
public static class MomentAftermath
{
    public const int MoraleStep = 3;
    public const double FormStep = 0.15;

    public static void Apply(IEnumerable<Player> players, IEnumerable<MomentMark> marks)
    {
        var byId = players.ToDictionary(p => p.Id);

        foreach (var mark in marks)
        {
            if (!byId.TryGetValue(mark.PlayerId, out var player))
                continue;

            var sign = mark.Good ? 1 : -1;
            player.Morale = Math.Clamp(player.Morale + sign * MoraleStep, 0, 100);
            player.Form = Math.Clamp(Math.Round(player.Form + sign * FormStep, 2), 1.0, 10.0);
        }
    }
}
