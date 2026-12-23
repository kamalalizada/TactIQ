namespace TactIQ.Domain.Enums;

public enum MatchEventType
{
    Goal = 0,
    YellowCard = 1,
    RedCard = 2,
    Substitution = 3,
    Injury = 4,
    Assist = 5,
    Save = 6,
    ShotOffTarget = 7,
    Penalty = 8,
    OwnGoal = 9,
    /// <summary>A computer manager changed his side's approach; no player.</summary>
    TacticChange = 10
}
