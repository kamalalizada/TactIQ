using TactIQ.Domain.Entities;

namespace TactIQ.Application.Simulation;

/// <summary>
/// Picks a computer club's strongest eleven for the shape it plays. A club
/// that signs a better player puts him in the side; one that sells a starter
/// fills the gap with the next best. Each shirt goes to whoever is worth the
/// most in that role, the best pairings first, so a centre-back is not spent
/// at left-back while a full-back sits out.
/// </summary>
public static class ElevenPicker
{
    public static void PickBest(Team club)
    {
        var shape = FormationShape.IsKnown(club.Formation)
            ? FormationShape.Of(club.Formation)
            : FormationShape.Of("4-4-2");

        var pairings = Enumerable.Range(0, shape.Count)
            .SelectMany(slot => club.Players.Select(p => (
                Slot: slot,
                Player: p,
                Fit: RoleFitness.For(p.Role, shape[slot]),
                Worth: p.Overall * RoleFitness.For(p.Role, shape[slot]))))
            .OrderByDescending(x => x.Worth)
            .ThenByDescending(x => x.Fit)
            .ToList();

        var chosen = new Dictionary<int, Player>();
        var used = new HashSet<Guid>();

        foreach (var (slot, player, _, _) in pairings)
        {
            if (chosen.Count == shape.Count)
                break;
            if (chosen.ContainsKey(slot) || used.Contains(player.Id))
                continue;

            chosen[slot] = player;
            used.Add(player.Id);
        }

        foreach (var player in club.Players)
            player.LeaveLineup();

        foreach (var (slot, player) in chosen)
        {
            player.IsStarter = true;
            player.LineupSlot = slot + 1;
        }
    }
}
