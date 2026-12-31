namespace TactIQ.Application.Simulation;

/// <summary>What happened at one step of an attacking move.</summary>
public enum PlayStepKind
{
    /// <summary>The defence won the ball in the channel.</summary>
    Tackle,
    Foul,
    YellowCard,
    RedCard,
    Injury,
    /// <summary>A ball from the flank into the box.</summary>
    Cross,
    Corner,
    FreeKick,
    Penalty,
    Shot,
    /// <summary>A dead ball swung in and headed away; nobody got a shot off.</summary>
    Cleared,
    OwnGoal
}

public enum ShotOutcome
{
    Goal,
    Saved,
    Wide,
    Blocked
}

/// <param name="PlayerId">Who does it: the tackler, the offender, the crosser, the taker, the shooter.</param>
/// <param name="PartnerId">The team-mate who set a shot up.</param>
/// <param name="OpponentId">The other side's man in it: the keeper who saved, the defender who blocked, the player fouled for a penalty.</param>
public sealed record PlayStep(
    PlayStepKind Kind,
    Guid? PlayerId = null,
    Guid? PartnerId = null,
    Guid? OpponentId = null,
    ShotKind? Shot = null,
    double? Xg = null,
    ShotOutcome? Outcome = null);

/// <summary>
/// One attacking move as the engine played it: who had the ball, down which
/// channel, and each step that followed. A live match sends these to the page,
/// which draws them on the pitch; nothing about them is stored.
/// </summary>
public sealed record PlayMoment(int Minute, Guid TeamId, Lane Lane, IReadOnlyList<PlayStep> Steps);

/// <summary>
/// A move being resolved: the events it produces and, when someone is
/// watching, the steps it took. Recording never draws a random number, so a
/// match plays out the same whether or not it is watched.
/// </summary>
internal sealed class Move(bool record)
{
    /// <summary>The minute it is played in, for a shot the manager is asked to take.</summary>
    public int Minute { get; init; }

    /// <summary>The channel the move went down.</summary>
    public Lane Lane { get; set; }

    public List<AttackOutcome> Outcomes { get; } = [];

    public List<PlayStep>? Steps { get; } = record ? [] : null;

    public void Add(AttackOutcome outcome) => Outcomes.Add(outcome);

    public void Step(
        PlayStepKind kind,
        MatchPlayer? player = null,
        MatchPlayer? partner = null,
        MatchPlayer? opponent = null,
        ShotKind? shot = null,
        double? xg = null,
        ShotOutcome? outcome = null)
    {
        Steps?.Add(new PlayStep(
            kind,
            player?.Id,
            partner?.Id,
            opponent?.Id,
            shot,
            xg is null ? null : Math.Round(xg.Value, 2),
            outcome));
    }
}
