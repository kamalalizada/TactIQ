using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <param name="Owner">The side the event counts for: the scorer's side for a
/// goal, the side that benefits for an own goal, the offender's for a card.</param>
public record AttackOutcome(
    MatchEventType Type,
    MatchPlayer? Player,
    MatchPlayer? Assist,
    string Description,
    MatchSide Owner);

/// <summary>
/// Plays out a single attacking move. The move picks a channel, where the
/// attackers put into that channel meet the defenders covering it. If the
/// defence wins, someone is credited with the tackle and the ball may go out
/// for a corner; if the attack wins, a chance is made and somebody shoots.
/// A foul on the way can bring a card, a free kick or a penalty.
///
/// Open play lives here; shooting is in <c>AttackResolver.Finishing.cs</c>
/// and set pieces in <c>AttackResolver.SetPieces.cs</c>.
/// </summary>
public partial class AttackResolver(Random random, Commentary say)
{
    public AttackResolver(Random random) : this(random, new Commentary(random)) { }

    public IReadOnlyList<AttackOutcome> Resolve(MatchSide attacking, MatchSide defending, int minute) =>
        Resolve(attacking, defending, minute, null);

    /// <param name="moments">When given, the move's steps are added to it as a
    /// <see cref="PlayMoment"/>, for a live match to draw.</param>
    public IReadOnlyList<AttackOutcome> Resolve(MatchSide attacking, MatchSide defending, int minute, List<PlayMoment>? moments)
    {
        var move = new Move(moments is not null) { Minute = minute };

        var lane = PickLane(attacking);
        move.Lane = lane;
        attacking.Stats.AttacksByLane[(int)lane]++;

        Play(attacking, defending, lane, move);

        moments?.Add(new PlayMoment(minute, attacking.Team.Id, lane, move.Steps!));
        return move.Outcomes;
    }

    private void Play(MatchSide attacking, MatchSide defending, Lane lane, Move move)
    {
        if (random.NextDouble() < EngineConstants.FoulChancePerAttack * defending.FoulFactor)
        {
            Foul(attacking, defending, lane, move);
            return;
        }

        var pressure = Pressure(attacking, defending, lane);

        if (random.NextDouble() > pressure * EngineConstants.BaseChanceConversion)
        {
            // The defence wins it. Whoever covers that channel best is the most
            // likely to have made the tackle.
            var stopper = PickWeighted(Outfield(defending),
                p => LaneShares.For(p.PlayedRole).Defence[(int)lane.Facing()] * LaneShares.DefenceScore(p));
            if (stopper is not null)
                stopper.Stats.Tackles++;
            move.Step(PlayStepKind.Tackle, stopper);

            var cornerChance = lane == Lane.Centre
                ? EngineConstants.CornerFromCentralDefending
                : EngineConstants.CornerFromWideDefending;
            if (random.NextDouble() < cornerChance)
                Corner(attacking, defending, move);

            return;
        }

        Chance(attacking, defending, lane, pressure, move);
    }

    /// <summary>
    /// The attack's chance of beating the cover in a channel. Both sides are
    /// sums over the players involved, so numbers count as well as quality.
    /// <paramref name="lane"/> is the attacking side's channel; it meets the
    /// defenders on the other flank of their own shape.
    /// </summary>
    public static double Pressure(MatchSide attacking, MatchSide defending, Lane lane)
    {
        var a = Math.Pow(attacking.LaneAttack(lane), EngineConstants.LaneDuelExponent);
        var d = Math.Pow(defending.LaneDefence(lane.Facing()), EngineConstants.LaneDuelExponent);
        return a / (a + d);
    }

    /// <summary>
    /// A side builds where it is strong: wingers drag the play wide, a
    /// crowded centre keeps it through the middle.
    /// </summary>
    private Lane PickLane(MatchSide side)
    {
        var weights = LaneShares.All.Select(l => Math.Max(0.05, side.LaneAttack(l) * side.LaneWeight(l))).ToArray();
        var target = random.NextDouble() * weights.Sum();
        for (var i = 0; i < weights.Length; i++)
        {
            target -= weights[i];
            if (target <= 0)
                return (Lane)i;
        }

        return Lane.Centre;
    }

    /// <summary>
    /// A chance has been made. Down a flank it is either a cross into the box,
    /// met by whoever is strongest in the air, or the wide man cutting in to
    /// shoot himself. Through the middle the central players finish it.
    /// </summary>
    private void Chance(MatchSide attacking, MatchSide defending, Lane lane, double pressure, Move move)
    {
        var outfield = Outfield(attacking);
        if (outfield.Count == 0)
            return;

        if (lane != Lane.Centre && random.NextDouble() < EngineConstants.CrossShare + attacking.CrossShift)
        {
            var crosser = PickWeighted(outfield,
                p => LaneShares.For(p.PlayedRole).Attack[(int)lane] * p.Passing);
            if (crosser is null)
                return;
            move.Step(PlayStepKind.Cross, crosser);

            if (TryOwnGoal(attacking, defending, move))
                return;

            var target = PickWeighted(outfield.Where(p => p != crosser).ToList(),
                p => (LaneShares.For(p.PlayedRole).Attack[(int)Lane.Centre] + 0.15) * Math.Pow(LaneShares.AerialScore(p) / 60.0, 2));
            if (target is null)
                return;

            Shoot(attacking, defending, target, crosser, ShotKind.Header, pressure, move,
                laneQuality: EngineConstants.FlankChanceQuality);
            return;
        }

        var shooter = PickWeighted(outfield,
            p => LaneShares.For(p.PlayedRole).Attack[(int)lane] * (p.Shooting / 60.0));
        if (shooter is null)
            return;

        // Not every shot follows a pass that made it.
        MatchPlayer? creator = null;
        if (random.NextDouble() >= EngineConstants.UnassistedShare)
        {
            creator = PickWeighted(outfield.Where(p => p != shooter).ToList(),
                p => (LaneShares.For(p.PlayedRole).Possession + LaneShares.For(p.PlayedRole).Attack[(int)lane]) * (p.Passing / 60.0));
        }

        Shoot(attacking, defending, shooter, creator, ShotKind.OpenPlay, pressure, move,
            laneQuality: lane == Lane.Centre ? EngineConstants.CentreChanceQuality : EngineConstants.FlankChanceQuality);
    }

    /// <summary>A defender turns a cross into his own net.</summary>
    private bool TryOwnGoal(MatchSide attacking, MatchSide defending, Move move)
    {
        if (random.NextDouble() >= EngineConstants.OwnGoalPerCross)
            return false;

        var unlucky = PickWeighted(Outfield(defending),
            p => LaneShares.For(p.PlayedRole).Defence[(int)Lane.Centre] + 0.05);
        if (unlucky is null)
            return false;

        unlucky.Stats.OwnGoals++;
        move.Step(PlayStepKind.OwnGoal, unlucky);
        ScoreGoal(attacking, defending);
        move.Add(new AttackOutcome(MatchEventType.OwnGoal, unlucky, null,
            say.OwnGoal(unlucky, attacking.Team.Name), attacking));
        return true;
    }

    private void Foul(MatchSide attacking, MatchSide defending, Lane lane, Move move)
    {
        var offender = PickWeighted(Outfield(defending),
            p => LaneShares.For(p.PlayedRole).Defence[(int)lane.Facing()] + 0.10);
        if (offender is null)
            return;

        offender.Stats.Fouls++;
        defending.Stats.Fouls++;
        move.Step(PlayStepKind.Foul, offender);

        var roll = random.NextDouble();
        if (roll < EngineConstants.StraightRedFromFoul)
        {
            offender.SendOff();
            defending.Stats.RedCards++;
            move.Step(PlayStepKind.RedCard, offender);
            move.Add(new AttackOutcome(MatchEventType.RedCard, offender, null, say.StraightRed(offender), defending));
        }
        else if (roll < EngineConstants.YellowFromFoul)
        {
            // A player already on a booking is far more careful, so second
            // yellows stay rare rather than following from a busy match.
            if (offender.YellowCards == 0 || random.NextDouble() < EngineConstants.SecondYellowChance)
            {
                var second = offender.Book();
                defending.Stats.YellowCards++;
                if (second)
                    defending.Stats.RedCards++;
                move.Step(second ? PlayStepKind.RedCard : PlayStepKind.YellowCard, offender);
                move.Add(new AttackOutcome(
                    second ? MatchEventType.RedCard : MatchEventType.YellowCard,
                    offender, null,
                    second ? say.SecondYellow(offender) : say.Yellow(offender),
                    defending));
            }
        }
        else if (random.NextDouble() < EngineConstants.InjuryChancePerFoul)
        {
            // A hard challenge that hurts someone rather than earning a card.
            var victim = PickWeighted(attacking.OnPitch.ToList(), _ => 1.0);
            if (victim is not null)
            {
                victim.Injure(InjuryRules.ContactKind(random));
                move.Step(PlayStepKind.Injury, victim);
                move.Add(new AttackOutcome(MatchEventType.Injury, victim, null, say.Injury(victim), attacking));
            }
        }

        // Where it happened decides what comes of it.
        var spot = random.NextDouble();
        if (spot < EngineConstants.PenaltyFromFoul)
            Penalty(attacking, defending, offender, move);
        else if (spot < EngineConstants.PenaltyFromFoul + EngineConstants.DangerousFreeKickFromFoul)
            FreeKick(attacking, defending, move);
    }

    private static List<MatchPlayer> Outfield(MatchSide side) =>
        side.OnPitch.Where(p => p.Position != Position.GK).ToList();

    private MatchPlayer? PickWeighted(List<MatchPlayer> candidates, Func<MatchPlayer, double> weight)
    {
        if (candidates.Count == 0)
            return null;

        var weights = candidates.Select(c => Math.Max(0.01, weight(c))).ToList();
        var target = random.NextDouble() * weights.Sum();

        for (var i = 0; i < candidates.Count; i++)
        {
            target -= weights[i];
            if (target <= 0)
                return candidates[i];
        }

        return candidates[^1];
    }
}
