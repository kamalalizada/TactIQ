using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

public enum ShotKind
{
    OpenPlay,
    Header,
    FreeKick,
    Penalty
}

public partial class AttackResolver
{
    /// <summary>
    /// A shot. Its expected-goal value is worked out first — how good the
    /// chance was, how good the finisher is at this kind of shot, how good the
    /// keeper is — and the dice then decide whether it goes in. So the xG a
    /// match reports is the engine's own reckoning, not a figure laid on top.
    /// </summary>
    private void Shoot(
        MatchSide attacking,
        MatchSide defending,
        MatchPlayer shooter,
        MatchPlayer? creator,
        ShotKind kind,
        double pressure,
        Move move,
        bool fromSetPiece = false,
        double laneQuality = 1.0)
    {
        var keeper = defending.Keeper;
        var keeperQuality = keeper is null ? 0.35 : keeper.Goalkeeping / 100.0;

        var skill = kind switch
        {
            ShotKind.Header => LaneShares.AerialScore(shooter) / 100.0,
            ShotKind.FreeKick => (shooter.Shooting * 0.6 + shooter.Passing * 0.4) / 100.0,
            _ => (shooter.Shooting * 0.7 + shooter.Dribbling * 0.3) / 100.0
        };

        var baseXg = kind switch
        {
            ShotKind.Header => EngineConstants.HeaderXg,
            ShotKind.FreeKick => EngineConstants.FreeKickXg,
            _ => EngineConstants.OpenPlayXg
        };

        // Most chances are half-chances; a few are clear. The spread follows a
        // log-normal with a mean of one, and a channel won convincingly makes
        // for a better chance than one squeezed out.
        var quality = kind == ShotKind.FreeKick ? 1.0 : ChanceQuality() * (0.5 + pressure);

        // How the two sides set up changes the chance: a hurried or long-ball
        // side makes scrappier ones, and a high line gives pace room in behind.
        if (kind is ShotKind.OpenPlay or ShotKind.Header)
            quality *= attacking.ChanceQualityFactor * defending.LineExposureTo(shooter) * laneQuality;
        var xg = Math.Clamp(baseXg * quality * skill * (1 - keeperQuality * EngineConstants.KeeperShare), 0.01, 0.85);

        // Seen before it is struck, an open play shot might yet be charged
        // down, so its expected value carries that risk; the chance of
        // scoring once it gets through is the full figure.
        var mayBeBlocked = kind == ShotKind.OpenPlay;
        var reportedXg = mayBeBlocked ? xg * (1 - EngineConstants.BlockChance) : xg;

        shooter.Stats.Shots++;
        attacking.Stats.Shots++;
        shooter.Stats.Xg += reportedXg;
        attacking.Stats.Xg += reportedXg;
        if (creator is not null)
            creator.Stats.KeyPasses++;

        // Open play shots can be charged down before the keeper sees them.
        if (mayBeBlocked && random.NextDouble() < EngineConstants.BlockChance)
        {
            var blocker = PickWeighted(Outfield(defending),
                p => LaneShares.For(p.PlayedRole).Defence[(int)Lane.Centre] + 0.1);
            attacking.Stats.ShotsBlocked++;
            move.Step(PlayStepKind.Shot, shooter, creator, blocker, kind, reportedXg, ShotOutcome.Blocked);
            if (blocker is not null)
            {
                blocker.Stats.Blocks++;
                move.Add(new AttackOutcome(MatchEventType.ShotOffTarget, shooter, null,
                    say.Blocked(shooter, blocker), attacking));
            }

            if (random.NextDouble() < EngineConstants.CornerFromBlock)
                Corner(attacking, defending, move);
            return;
        }

        var onTarget = Math.Clamp(EngineConstants.OnTargetBase + EngineConstants.OnTargetSkill * skill, xg + 0.05, 0.92);

        // A clear chance for the manager's side in a live match is his to take:
        // the move stops here and waits for him.
        if (attacking.Moments is { } moments && moments.WantsShot(xg))
        {
            moments.Pending = new PendingMoment
            {
                Kind = MomentKind.Shot,
                Minute = move.Minute,
                Attacking = attacking,
                Defending = defending,
                Shooter = shooter,
                Creator = creator,
                Keeper = keeper,
                ShotKind = kind,
                Chance = xg,
                ReportedXg = reportedXg,
                OnTarget = onTarget,
                FromSetPiece = fromSetPiece,
                Move = move,
                OutcomesBefore = move.Outcomes.Count
            };
            return;
        }

        var roll = random.NextDouble();
        var outcome = roll < xg
            ? ShotOutcome.Goal
            : roll < onTarget && keeper is not null ? ShotOutcome.Saved : ShotOutcome.Wide;

        Land(attacking, defending, shooter, creator, keeper, kind, reportedXg, fromSetPiece, move, outcome);
    }

    /// <summary>What a shot that was struck comes to: a goal, a save or a miss.</summary>
    private void Land(
        MatchSide attacking,
        MatchSide defending,
        MatchPlayer shooter,
        MatchPlayer? creator,
        MatchPlayer? keeper,
        ShotKind kind,
        double reportedXg,
        bool fromSetPiece,
        Move move,
        ShotOutcome outcome)
    {
        if (outcome == ShotOutcome.Saved && keeper is null)
            outcome = ShotOutcome.Wide;

        if (outcome == ShotOutcome.Goal)
        {
            shooter.Stats.ShotsOnTarget++;
            attacking.Stats.ShotsOnTarget++;
            shooter.Stats.Goals++;
            if (creator is not null)
                creator.Stats.Assists++;
            if (fromSetPiece)
                attacking.Stats.SetPieceGoals++;
            ScoreGoal(attacking, defending);
            move.Step(PlayStepKind.Shot, shooter, creator, keeper, kind, reportedXg, ShotOutcome.Goal);

            var line = kind switch
            {
                ShotKind.Header => say.Header(shooter, creator, attacking.Team.Name),
                ShotKind.FreeKick => say.FreeKickGoal(shooter, attacking.Team.Name),
                _ => say.Goal(shooter, creator, attacking.Team.Name)
            };
            move.Add(new AttackOutcome(MatchEventType.Goal, shooter, creator, line, attacking));
        }
        else if (outcome == ShotOutcome.Saved && keeper is not null)
        {
            shooter.Stats.ShotsOnTarget++;
            attacking.Stats.ShotsOnTarget++;
            keeper.Stats.Saves++;
            defending.Stats.Saves++;
            move.Step(PlayStepKind.Shot, shooter, creator, keeper, kind, reportedXg, ShotOutcome.Saved);
            move.Add(new AttackOutcome(MatchEventType.Save, keeper, null, say.Save(shooter, keeper), defending));

            if (random.NextDouble() < EngineConstants.CornerFromSave)
                Corner(attacking, defending, move);
        }
        else
        {
            move.Step(PlayStepKind.Shot, shooter, creator, null, kind, reportedXg, ShotOutcome.Wide);
            move.Add(new AttackOutcome(MatchEventType.ShotOffTarget, shooter, null, say.Wide(shooter), attacking));
        }
    }

    /// <summary>Log-normal with mean one: many poor chances, a few very good ones.</summary>
    private double ChanceQuality()
    {
        // Box–Muller for a standard normal draw.
        var u1 = 1.0 - random.NextDouble();
        var u2 = random.NextDouble();
        var normal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        const double sigma = EngineConstants.ChanceQualitySpread;
        return Math.Exp(sigma * normal - sigma * sigma / 2);
    }

    /// <summary>A goal: the score moves, and the beaten side's keeper and
    /// defenders on the pitch are charged with it.</summary>
    private static void ScoreGoal(MatchSide attacking, MatchSide defending)
    {
        attacking.Goals++;
        foreach (var p in defending.OnPitch.Where(p => p.Position is Position.GK or Position.DEF))
            p.Stats.GoalsConceded++;
    }
}
