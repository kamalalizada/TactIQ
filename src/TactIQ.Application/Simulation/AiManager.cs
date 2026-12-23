using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>A change the computer made, for the engine to report.</summary>
public record AiSubstitution(MatchPlayer Incoming, MatchPlayer Outgoing, int Minute);

/// <summary>
/// The manager of every club the player does not run. Before kick-off he
/// rests tired legs and sets his side up for the opponent; during the match he
/// replaces the injured, freshens the tired, chases a game he is losing and
/// shuts one he is winning. He keeps to the same laws as the player: five
/// changes in at most three stoppages, and a line-up that stays legal.
/// </summary>
public class AiManager
{
    /// <summary>Rating points a deputy must bring over a tired starter, on the day, before the starter is rested; it keeps a side from changing for nothing.</summary>
    public const double RotationMargin = 1.0;

    /// <summary>Condition a deputy must have to come in for a starter out of form.</summary>
    public const int RotateBelowCondition = 68;
    public const int DeputyMaxDrop = 6;

    /// <summary>Average-rating gap at which a side changes its approach.</summary>
    public const double StyleGap = 4.0;

    /// <summary>Stamina below which a player is worth taking off.</summary>
    public const double TiredBelow = 72.0;

    public const int MaxWindows = 3;

    private readonly Random _random;
    private readonly int[] _windows;
    private TacticalStyle _plannedStyle = TacticalStyle.Balanced;
    private TeamInstructions _plannedInstructions = new();

    /// <summary>Pace edge, in rating points, of the opponent's forwards over his back line at which he drops deep.</summary>
    public const double PaceThreatGap = 8.0;

    /// <summary>Minute from which a side behind presses and quickens, and a side one up slows it down.</summary>
    public const int ChaseFromMinute = 70;
    public const int ProtectFromMinute = 80;

    private static readonly HashSet<PlayerRole> WideRoles =
        [PlayerRole.LW, PlayerRole.RW, PlayerRole.LM, PlayerRole.RM, PlayerRole.LWB, PlayerRole.RWB];

    /// <param name="windows">The minutes of the planned changes; drawn at random
    /// around the hour, around 70 and late on unless given.</param>
    public AiManager(Random random, int[]? windows = null)
    {
        _random = random;
        _windows = windows ?? [random.Next(58, 67), random.Next(68, 77), random.Next(78, 85)];
    }

    public TacticalStyle PlannedStyle => _plannedStyle;

    /// <summary>True for the manager's assistant, who keeps the manager's plan.</summary>
    public bool KeepsPlan { get; private init; }

    /// <summary>
    /// The bench of the manager's own side in a match settled at once. He
    /// fields the manager's eleven with his formation, style and instructions,
    /// and changes nothing of it; he only replaces the injured, a keeper sent
    /// off and, at the planned windows, the tired.
    /// </summary>
    public static AiManager Assistant(Random random, MatchSide own) => new(random)
    {
        KeepsPlan = true,
        _plannedStyle = own.Style,
        _plannedInstructions = own.Instructions.Copy(),
    };

    /// <summary>Rotation and the game plan, once both line-ups are known.</summary>
    public void PrepareMatch(MatchSide own, MatchSide opponent)
    {
        Rotate(own);
        _plannedStyle = StyleFor(own, opponent);
        own.Style = _plannedStyle;
        _plannedInstructions = InstructionsFor(own, opponent);
        own.Instructions = _plannedInstructions.Copy();
    }

    /// <summary>
    /// Instructions for the match ahead. A clearly stronger side presses; a
    /// clearly weaker one drops deep, as does any side whose
    /// back line would be outrun by the opponent's forwards. A side with wide
    /// men plays wide, one without them keeps it narrow.
    /// </summary>
    public static TeamInstructions InstructionsFor(MatchSide own, MatchSide opponent)
    {
        var gap = AverageRating(own) - AverageRating(opponent) + (own.IsHome ? 1.5 : -1.5);
        var instructions = new TeamInstructions();

        if (gap >= StyleGap)
            instructions.Pressing = InstructionLevel.High;
        else if (gap <= -StyleGap)
            instructions.DefensiveLine = InstructionLevel.Low;

        var wide = own.OnPitch.Count(p => WideRoles.Contains(p.PlayedRole));
        instructions.Width = wide >= 2 ? InstructionLevel.High
            : wide == 0 ? InstructionLevel.Low
            : InstructionLevel.Normal;

        var theirPace = opponent.OnPitch.Where(p => p.Position == Position.FWD).Select(p => (double)p.Pace).DefaultIfEmpty(0).Average();
        var ourPace = own.OnPitch.Where(p => p.Position == Position.DEF).Select(p => (double)p.Pace).DefaultIfEmpty(100).Average();
        if (theirPace - ourPace >= PaceThreatGap)
            instructions.DefensiveLine = InstructionLevel.Low;

        return instructions;
    }

    /// <summary>
    /// Behind late on, he presses and quickens the game; one up near the end,
    /// he slows it and drops the line. Otherwise the plan stands.
    /// </summary>
    private TeamInstructions InstructionsForTheScore(MatchSide own, MatchSide opponent, int minute)
    {
        var lead = own.Goals - opponent.Goals;
        var instructions = _plannedInstructions.Copy();

        if (lead < 0 && minute >= ChaseFromMinute)
        {
            instructions.Tempo = InstructionLevel.High;
            instructions.Pressing = InstructionLevel.High;
            instructions.DefensiveLine = InstructionLevel.High;
        }
        else if (lead == 1 && minute >= ProtectFromMinute)
        {
            instructions.Tempo = InstructionLevel.Low;
            instructions.DefensiveLine = InstructionLevel.Low;
        }

        return instructions;
    }

    /// <summary>
    /// Rests a tired starter when a fresher deputy from the same line would
    /// play his role better today: each is rated in that role and worn down by
    /// the condition he brings, as the engine will wear him. Over a season with
    /// midweek European nights this is what keeps a squad from wearing itself
    /// out. A starter badly out of form gives way to a deputy who is in it.
    /// </summary>
    public static void Rotate(MatchSide side)
    {
        // The most tired first, so the freshest deputy goes where he helps most.
        foreach (var starter in side.OnPitch
                     .Where(p => p.Source.Condition < 100)
                     .OrderBy(p => p.Source.Condition)
                     .ToList())
        {
            var role = starter.PlayedRole;
            var deputy = side.Players
                .Where(p => !p.OnPitch && !p.SubbedOff && p.Source.IsAvailable
                    && p.Source.Condition > starter.Source.Condition
                    && RoleFitness.LineOf(p.NaturalRole) == RoleFitness.LineOf(role))
                .OrderByDescending(p => p.ReadinessFor(role))
                .FirstOrDefault();

            if (deputy is null || deputy.ReadinessFor(role) < starter.ReadinessFor(role) + RotationMargin)
                continue;

            deputy.PlayedRole = role;
            starter.OnPitch = false;
            deputy.OnPitch = true;
        }

        // A starter out of form makes way for a deputy in it, if the deputy is
        // not much the weaker player.
        foreach (var starter in side.OnPitch.Where(p => p.Source.Form < PlayerSpirit.PoorForm).ToList())
        {
            var deputy = side.Players
                .Where(p => !p.OnPitch && p.Source.IsAvailable
                    && p.NaturalRole == starter.PlayedRole
                    && p.Source.Form >= PlayerSpirit.GoodForm
                    && p.Source.Condition >= RotateBelowCondition
                    && p.NaturalOverall >= starter.NaturalOverall - DeputyMaxDrop)
                .OrderByDescending(p => p.NaturalOverall)
                .FirstOrDefault();

            if (deputy is null)
                continue;

            deputy.PlayedRole = starter.PlayedRole;
            starter.OnPitch = false;
            deputy.OnPitch = true;
        }
    }

    /// <summary>A clearly weaker side sits deep; a clearly stronger one goes at it.</summary>
    public static TacticalStyle StyleFor(MatchSide own, MatchSide opponent)
    {
        var gap = AverageRating(own) - AverageRating(opponent) + (own.IsHome ? 1.5 : -1.5);

        return gap <= -StyleGap ? TacticalStyle.Defensive
            : gap >= StyleGap ? TacticalStyle.Attacking
            : TacticalStyle.Balanced;
    }

    private static double AverageRating(MatchSide side) =>
        side.OnPitch.Select(p => (double)p.Overall).DefaultIfEmpty(50).Average();

    /// <summary>What the manager does this minute.</summary>
    public IReadOnlyList<AiSubstitution> Act(MatchSide own, MatchSide opponent, int minute)
    {
        var changes = new List<AiSubstitution>();

        ReplaceTheInjured(own, minute, changes);
        ReplaceTheKeeper(own, minute, changes);

        if (!KeepsPlan)
        {
            own.Style = StyleForTheScore(own, opponent, minute);
            own.Instructions = InstructionsForTheScore(own, opponent, minute);
        }

        if (_windows.Contains(minute))
            PlannedChanges(own, opponent, minute, changes);

        return changes;
    }

    /// <summary>
    /// Losing after the hour, he goes for it. One up late on, he protects it.
    /// Two up, he stops pushing.
    /// </summary>
    private TacticalStyle StyleForTheScore(MatchSide own, MatchSide opponent, int minute)
    {
        var lead = own.Goals - opponent.Goals;

        if (lead < 0 && minute >= 60)
            return TacticalStyle.Attacking;
        if (lead == 1 && minute >= 75)
            return TacticalStyle.Defensive;
        if (lead >= 2)
            return _plannedStyle == TacticalStyle.Defensive ? TacticalStyle.Defensive : TacticalStyle.Balanced;

        return _plannedStyle;
    }

    private bool CanChange(MatchSide side, int minute) =>
        side.SubstitutionsUsed < Seeding.SquadRules.MaxSubstitutions
        && (side.SubstitutionWindows.Count < MaxWindows || side.SubstitutionWindows.Contains(minute));

    private void ReplaceTheInjured(MatchSide own, int minute, List<AiSubstitution> changes)
    {
        foreach (var hurt in own.Players.Where(p => p.Injured && !p.SubbedOff).ToList())
        {
            if (!CanChange(own, minute))
                return;

            var deputy = BestDeputy(own, hurt.PlayedRole);
            if (deputy is not null && own.TrySubstitute(hurt, deputy, minute, out _))
                changes.Add(new AiSubstitution(deputy, hurt, minute));
            else
                hurt.SubbedOff = true; // nobody to send on; stop looking at him
        }
    }

    /// <summary>With the keeper sent off, a substitute keeper comes on for an outfielder.</summary>
    private static void ReplaceTheKeeper(MatchSide own, int minute, List<AiSubstitution> changes)
    {
        if (own.Keeper is not null || own.SubstitutionsUsed >= Seeding.SquadRules.MaxSubstitutions)
            return;

        var keeper = own.Bench.FirstOrDefault(p => p.NaturalRole == PlayerRole.GK);
        var sacrificed = own.OnPitch
            .OrderBy(p => p.Position == Position.FWD ? 0 : p.Position == Position.MID ? 1 : 2)
            .ThenBy(p => p.Overall)
            .FirstOrDefault();

        if (keeper is null || sacrificed is null)
            return;

        if (own.TrySubstitute(sacrificed, keeper, minute, out _))
        {
            keeper.PlayedRole = PlayerRole.GK;
            changes.Add(new AiSubstitution(keeper, sacrificed, minute));
        }
    }

    private void PlannedChanges(MatchSide own, MatchSide opponent, int minute, List<AiSubstitution> changes)
    {
        var lead = own.Goals - opponent.Goals;
        var made = 0;

        // Chasing the game: a defensive man off, a forward on.
        if (lead < 0 && minute >= 65 && CanChange(own, minute) && TryReshape(own, minute, attacking: true, changes))
            made++;

        // Protecting a narrow lead late on: a forward off, a defender on.
        if (lead == 1 && minute >= 78 && CanChange(own, minute) && TryReshape(own, minute, attacking: false, changes))
            made++;

        // Fresh legs for the most tired, a booked man at risk now and then.
        var candidates = own.OnPitch
            .Where(p => p.Position != Position.GK)
            .Where(p => p.Stamina < TiredBelow || (p.YellowCards > 0 && p.Position == Position.DEF && _random.NextDouble() < 0.3))
            .OrderBy(p => p.Stamina)
            .ToList();

        foreach (var tired in candidates)
        {
            if (made >= 2 || !CanChange(own, minute))
                break;

            var deputy = BestDeputy(own, tired.PlayedRole);
            if (deputy is null)
                continue;

            // Only worth it if the newcomer is better than the tired man is now.
            var deputyNow = deputy.NaturalOverall * RoleFitness.For(deputy.NaturalRole, tired.PlayedRole);
            if (deputyNow < tired.Overall * Freshness(tired) - 4)
                continue;

            if (own.TrySubstitute(tired, deputy, minute, out _))
            {
                changes.Add(new AiSubstitution(deputy, tired, minute));
                made++;
            }
        }
    }

    private static double Freshness(MatchPlayer p) => 0.75 + 0.25 * (p.Stamina / 100.0);

    /// <summary>
    /// Swaps a holding player or a spare defender for a forward (or the other
    /// way round), with the newcomer in his own position, so the shape — and
    /// with it the weight in each channel — really changes.
    /// </summary>
    private static bool TryReshape(MatchSide own, int minute, bool attacking, List<AiSubstitution> changes)
    {
        var outgoingLine = attacking ? new[] { PlayerRole.CDM, PlayerRole.CB, PlayerRole.CM } : [PlayerRole.ST, PlayerRole.CAM, PlayerRole.LW, PlayerRole.RW];
        var incomingRoles = attacking
            ? new[] { PlayerRole.ST, PlayerRole.CAM, PlayerRole.LW, PlayerRole.RW }
            : [PlayerRole.CB, PlayerRole.CDM];

        var outgoingOptions = own.OnPitch
            .Where(p => outgoingLine.Contains(p.PlayedRole))
            .OrderBy(p => Array.IndexOf(outgoingLine, p.PlayedRole))
            .ThenBy(p => p.Stamina)
            .ToList();

        var incomingOptions = own.Bench
            .Where(p => incomingRoles.Contains(p.NaturalRole))
            .OrderByDescending(p => p.NaturalOverall)
            .ToList();

        foreach (var outgoing in outgoingOptions)
        {
            foreach (var incoming in incomingOptions)
            {
                var roles = own.OnPitch.Where(p => p != outgoing).Select(p => p.PlayedRole).Append(incoming.NaturalRole).ToList();
                if (LineupRules.Problem(roles) is not null)
                    continue;

                if (!own.TrySubstitute(outgoing, incoming, minute, out _))
                    return false;

                // He plays where he plays best: that is the point of the change.
                incoming.PlayedRole = incoming.NaturalRole;
                changes.Add(new AiSubstitution(incoming, outgoing, minute));
                return true;
            }
        }

        return false;
    }

    /// <summary>The best man on the bench for a job: his own job first, then his own line.</summary>
    private static MatchPlayer? BestDeputy(MatchSide side, PlayerRole role) =>
        side.Bench
            .OrderByDescending(p => p.NaturalOverall * RoleFitness.For(p.NaturalRole, role) * (0.75 + 0.25 * p.Source.Condition / 100.0))
            .FirstOrDefault(p => RoleFitness.For(p.NaturalRole, role) >= 0.8);
}
