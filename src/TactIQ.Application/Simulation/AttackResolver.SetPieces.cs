using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>
/// Corners, free kicks and penalties. Each side's best man for the job takes
/// it — the best passer from a corner, the best striker of a ball from a free
/// kick, the best finisher from the spot — and the battle in the air is the
/// tallest and strongest of each side against each other, keeper included.
/// A taker the manager has named comes first while he is on the pitch.
/// </summary>
public partial class AttackResolver
{
    /// <summary>The best passer delivers it.</summary>
    public static MatchPlayer? CornerTaker(MatchSide side) =>
        Named(side, side.Team.CornerTakerId)
        ?? Outfield(side).OrderByDescending(p => p.Passing).FirstOrDefault();

    /// <summary>A free kick is struck, not just passed.</summary>
    public static MatchPlayer? FreeKickTaker(MatchSide side) =>
        Named(side, side.Team.FreeKickTakerId)
        ?? Outfield(side).OrderByDescending(p => p.Shooting * 0.6 + p.Passing * 0.4).FirstOrDefault();

    /// <summary>The coolest finisher on the pitch.</summary>
    public static MatchPlayer? PenaltyTaker(MatchSide side) =>
        Named(side, side.Team.PenaltyTakerId)
        ?? Outfield(side).OrderByDescending(p => p.Shooting).FirstOrDefault();

    /// <summary>The manager's man for the job, if he is on the pitch and not in goal.</summary>
    private static MatchPlayer? Named(MatchSide side, Guid? playerId) =>
        playerId is { } id
            ? side.OnPitch.FirstOrDefault(p => p.Id == id && p.Position != Position.GK)
            : null;

    private void Corner(MatchSide attacking, MatchSide defending, Move move)
    {
        attacking.Stats.Corners++;
        var taker = CornerTaker(attacking);
        move.Step(PlayStepKind.Corner, taker);
        DeadBallIntoTheBox(attacking, defending, taker, EngineConstants.CornerShotChance, move);
    }

    private void FreeKick(MatchSide attacking, MatchSide defending, Move move)
    {
        attacking.Stats.FreeKicks++;

        if (random.NextDouble() < EngineConstants.DirectFreeKickShare)
        {
            var taker = FreeKickTaker(attacking);
            move.Step(PlayStepKind.FreeKick, taker);
            if (taker is not null)
                Shoot(attacking, defending, taker, null, ShotKind.FreeKick, 0.5, move, fromSetPiece: true);
            return;
        }

        var crosser = CornerTaker(attacking);
        move.Step(PlayStepKind.FreeKick, crosser);
        DeadBallIntoTheBox(attacking, defending, crosser, EngineConstants.CrossedFreeKickShotChance, move);
    }

    /// <summary>
    /// A ball swung into the box. Whether anyone gets a head to it depends on
    /// how the attackers who go up compare in the air with those marking them
    /// and the keeper coming for it.
    /// </summary>
    private void DeadBallIntoTheBox(
        MatchSide attacking,
        MatchSide defending,
        MatchPlayer? taker,
        double baseShotChance,
        Move move)
    {
        if (taker is null)
            return;

        var attackersInTheAir = TopAerial(attacking, taker);
        var defendersInTheAir = TopAerial(defending, null);
        var keeperClaim = defending.Keeper is { } k ? k.Goalkeeping * EngineConstants.KeeperClaimWeight : 0;

        var ratio = attackersInTheAir / Math.Max(1.0, defendersInTheAir + keeperClaim);
        var shotChance = Math.Clamp(baseShotChance * ratio * ratio, 0.05, 0.6);

        if (TryOwnGoal(attacking, defending, move))
            return;

        if (random.NextDouble() >= shotChance)
        {
            move.Step(PlayStepKind.Cleared);
            return;
        }

        var target = PickWeighted(Outfield(attacking).Where(p => p != taker).ToList(),
            p => Math.Pow(LaneShares.AerialScore(p) / 60.0, 3));
        if (target is null)
            return;

        Shoot(attacking, defending, target, taker, ShotKind.Header, 0.5, move, fromSetPiece: true);
    }

    /// <summary>Average aerial strength of the four best in the air.</summary>
    private static double TopAerial(MatchSide side, MatchPlayer? except) =>
        Outfield(side)
            .Where(p => p != except)
            .Select(LaneShares.AerialScore)
            .OrderByDescending(s => s)
            .Take(4)
            .DefaultIfEmpty(1.0)
            .Average();

    /// <summary>How likely a penalty is to go in, from the taker's shooting and the keeper's handling.</summary>
    public static double PenaltyChance(MatchPlayer taker, MatchPlayer? keeper) =>
        Math.Clamp(
            EngineConstants.PenaltyConversion
                + EngineConstants.PenaltyTakerWeight * (taker.Shooting - 75) / 100.0
                - EngineConstants.PenaltyKeeperWeight * ((keeper?.Goalkeeping ?? 30) - 75) / 100.0,
            0.55, 0.93);

    private void Penalty(MatchSide attacking, MatchSide defending, MatchPlayer offender, Move move)
    {
        var taker = PenaltyTaker(attacking);
        if (taker is null)
            return;

        attacking.Stats.Penalties++;
        move.Step(PlayStepKind.Penalty, taker, null, offender);
        move.Add(new AttackOutcome(MatchEventType.Penalty, offender, null, say.PenaltyAwarded(offender), attacking));

        var keeper = defending.Keeper;
        var chance = PenaltyChance(taker, keeper);

        taker.Stats.Shots++;
        attacking.Stats.Shots++;
        taker.Stats.Xg += chance;
        attacking.Stats.Xg += chance;

        // In the manager's live match a penalty is his: he takes his side's and
        // keeps goal for the other's.
        var kind = attacking.Moments?.WantsPenalty() == true ? MomentKind.Penalty
            : defending.Moments?.WantsPenalty() == true ? MomentKind.PenaltyAgainst
            : (MomentKind?)null;

        if (kind is { } moment)
        {
            (moment == MomentKind.Penalty ? attacking : defending).Moments!.Pending = new PendingMoment
            {
                Kind = moment,
                Minute = move.Minute,
                Attacking = attacking,
                Defending = defending,
                Shooter = taker,
                Keeper = keeper,
                ShotKind = ShotKind.Penalty,
                Chance = chance,
                ReportedXg = chance,
                Move = move,
                OutcomesBefore = move.Outcomes.Count
            };
            return;
        }

        var roll = random.NextDouble();
        if (roll < chance)
        {
            LandPenalty(attacking, defending, taker, keeper, chance, move, ShotOutcome.Goal);
            return;
        }

        // Most misses are saves; the rest go wide or over.
        LandPenalty(attacking, defending, taker, keeper, chance, move,
            keeper is not null && random.NextDouble() < 0.7 ? ShotOutcome.Saved : ShotOutcome.Wide);
    }

    private void LandPenalty(
        MatchSide attacking,
        MatchSide defending,
        MatchPlayer taker,
        MatchPlayer? keeper,
        double chance,
        Move move,
        ShotOutcome outcome)
    {
        if (outcome == ShotOutcome.Saved && keeper is null)
            outcome = ShotOutcome.Wide;

        if (outcome == ShotOutcome.Goal)
        {
            taker.Stats.ShotsOnTarget++;
            attacking.Stats.ShotsOnTarget++;
            taker.Stats.Goals++;
            taker.Stats.PenaltiesScored++;
            attacking.Stats.SetPieceGoals++;
            ScoreGoal(attacking, defending);
            move.Step(PlayStepKind.Shot, taker, null, keeper, ShotKind.Penalty, chance, ShotOutcome.Goal);
            move.Add(new AttackOutcome(MatchEventType.Goal, taker, null,
                say.PenaltyGoal(taker, attacking.Team.Name), attacking));
            return;
        }

        taker.Stats.PenaltiesMissed++;

        if (outcome == ShotOutcome.Saved && keeper is not null)
        {
            taker.Stats.ShotsOnTarget++;
            attacking.Stats.ShotsOnTarget++;
            keeper.Stats.Saves++;
            defending.Stats.Saves++;
            move.Step(PlayStepKind.Shot, taker, null, keeper, ShotKind.Penalty, chance, ShotOutcome.Saved);
            move.Add(new AttackOutcome(MatchEventType.Save, keeper, null, say.PenaltySaved(taker, keeper), defending));
        }
        else
        {
            move.Step(PlayStepKind.Shot, taker, null, null, ShotKind.Penalty, chance, ShotOutcome.Wide);
            move.Add(new AttackOutcome(MatchEventType.ShotOffTarget, taker, null, say.PenaltyMissed(taker), attacking));
        }
    }
}
