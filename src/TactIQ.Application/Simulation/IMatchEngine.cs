using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

public interface IMatchEngine
{
    /// <summary>Plays a whole match at once. The side of <paramref name="managedTeamId"/>
    /// keeps the manager's line-up, formation and instructions; an assistant
    /// only makes the changes the match forces (the injured, the tired).
    /// Every other side is run by the computer.</summary>
    MatchSimulationResult SimulateInstant(Team home, Team away, Guid? managedTeamId = null);

    /// <summary>Prepares a team for a match that will be played minute by minute.</summary>
    MatchSide CreateSide(Team team, bool isHome, TacticalStyle style);

    /// <summary>Hands a side to the computer manager and lets him prepare for the
    /// opponent: rest tired legs, choose how to play.</summary>
    void HandToComputer(MatchSide side, MatchSide opponent);

    /// <summary>Rates the players and gathers the numbers at the final whistle.</summary>
    MatchStatistics FinalWhistle(MatchSide home, MatchSide away);

    /// <summary>Advances a live match by one minute.</summary>
    IReadOnlyList<SimulatedEvent> PlayMinute(MatchSide home, MatchSide away, int minute, List<PlayMoment>? moments = null);

    /// <summary>The decisive moment the last minute stopped at, if it did.</summary>
    MomentView? Waiting(MatchSide home, MatchSide away);

    /// <summary>
    /// Plays the waiting moment with the manager's answer, or as the engine
    /// would have if <paramref name="answer"/> is null, and finishes the move.
    /// </summary>
    MomentSettled Settle(MatchSide home, MatchSide away, MomentAnswer? answer, List<PlayMoment>? moments = null);

    /// <summary>Condition, cards and injuries to carry back into the league.</summary>
    IReadOnlyList<PlayerAftermath> Aftermath(MatchSide side);

    TeamStrength ComputeStrength(Team team, bool isHome, TacticalStyle style, double formModifier);

    double GoalChancePerMinute(TeamStrength attacking, TeamStrength defending);
}
