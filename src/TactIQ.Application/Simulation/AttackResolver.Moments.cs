using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>
/// A decisive moment settled: the shot the engine stopped at is struck with the
/// manager's answer, or as the engine would have struck it if he gave none, and
/// the move goes on from there as any other would.
/// </summary>
public partial class AttackResolver
{
    internal (IReadOnlyList<AttackOutcome> Outcomes, MomentResult Result) Conclude(PendingMoment moment, MomentAnswer? answer)
    {
        var keeping = moment.Kind == MomentKind.PenaltyAgainst;
        var policy = (keeping ? moment.Defending : moment.Attacking).Moments!;
        policy.Pending = null;
        policy.Resolving = true;

        try
        {
            ShotOutcome outcome;
            double x, y;
            DiveZone dive;
            var answered = answer is not null && (keeping ? answer.Dive is not null : answer.Power is not null);

            if (keeping)
            {
                // He picks where his keeper goes; the taker picks where to put it.
                var (saved, aim) = MomentRules.Save(
                    moment.Shooter.Shooting, moment.Keeper?.Goalkeeping ?? 30, answer?.Dive, random);
                outcome = moment.Keeper is null && saved == ShotOutcome.Saved ? ShotOutcome.Goal : saved;
                (x, y) = outcome == ShotOutcome.Wide ? WidePoint() : MomentRules.PointIn(aim, random);
                dive = answer?.Dive ?? (outcome == ShotOutcome.Saved ? aim : (DiveZone)random.Next(5));

                policy.Faced++;
                if (outcome != ShotOutcome.Goal)
                    policy.Saved++;
            }
            else
            {
                if (answered)
                    (outcome, x, y) = MomentRules.Strike(moment.Chance, moment.Shooter.Shooting, answer!, random);
                else
                {
                    // No answer: the engine strikes it as it would have.
                    outcome = AsTheEngineWould(moment);
                    (x, y) = outcome switch
                    {
                        ShotOutcome.Goal => MomentRules.PointIn(random.NextDouble() < 0.5 ? DiveZone.BottomLeft : DiveZone.TopRight, random),
                        ShotOutcome.Saved => MomentRules.PointIn(DiveZone.Middle, random),
                        _ => WidePoint()
                    };
                }

                dive = MomentRules.KeeperDiveFor(outcome, x, y, random);

                policy.Taken++;
                if (outcome == ShotOutcome.Goal)
                    policy.Scored++;
            }

            if (moment.ShotKind == ShotKind.Penalty)
                LandPenalty(moment.Attacking, moment.Defending, moment.Shooter, moment.Keeper, moment.Chance, moment.Move, outcome);
            else
                Land(moment.Attacking, moment.Defending, moment.Shooter, moment.Creator, moment.Keeper,
                    moment.ShotKind, moment.ReportedXg, moment.FromSetPiece, moment.Move, outcome);

            var result = new MomentResult(
                moment.Id, moment.Kind, outcome, Math.Round(x, 3), Math.Round(y, 3), dive, answered,
                moment.Shooter.Id, moment.Shooter.Name);

            return (moment.Move.Outcomes.Skip(moment.OutcomesBefore).ToList(), result);
        }
        finally
        {
            policy.Resolving = false;
        }
    }

    private ShotOutcome AsTheEngineWould(PendingMoment moment)
    {
        if (moment.ShotKind == ShotKind.Penalty)
            return MomentRules.UnplayedPenalty(moment.Chance, moment.Keeper is not null, random);

        var roll = random.NextDouble();
        return roll < moment.Chance
            ? ShotOutcome.Goal
            : roll < moment.OnTarget && moment.Keeper is not null ? ShotOutcome.Saved : ShotOutcome.Wide;
    }

    private (double X, double Y) WidePoint() => MomentRules.WidePoint(random);
}
