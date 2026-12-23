using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>
/// The 1–10 mark a player gets for a match, built from what he did: goals,
/// the passes that made chances, tackles and blocks, saves, cards, the
/// result, and for keepers and defenders the goals let in. Everyone starts
/// at 6.4; ten minutes on the pitch is the least that earns a mark.
/// </summary>
public static class PlayerRating
{
    public const int MinimumMinutes = 10;
    public const double Start = 6.4;

    public static double? For(PlayerStatLine s, Position line, int teamGoals, int opponentGoals)
    {
        if (s.Minutes < MinimumMinutes)
            return null;

        var r = Start;

        r += s.Goals * line switch
        {
            Position.DEF => 1.2,
            Position.MID => 1.0,
            _ => 0.9
        };
        r += s.Assists * 0.6;
        r += Math.Min(s.KeyPasses, 6) * 0.15;
        r += s.ShotsOnTarget * 0.10;
        r -= (s.Shots - s.ShotsOnTarget) * 0.05;
        r += Math.Min(s.Tackles, 10) * (line == Position.DEF ? 0.12 : 0.08);
        r += s.Blocks * 0.15;
        r += s.Saves * 0.25;
        r -= s.Fouls * 0.05;
        r -= s.YellowCards * 0.4;
        r -= s.RedCards * 1.5;
        r -= s.OwnGoals * 1.0;
        r -= s.PenaltiesMissed * 0.8;

        if (line is Position.GK or Position.DEF)
        {
            r -= s.GoalsConceded * (line == Position.GK ? 0.3 : 0.2);
            if (opponentGoals == 0 && s.Minutes >= 60)
                r += line == Position.GK ? 0.8 : 0.5;
        }

        r += teamGoals > opponentGoals ? 0.3 : teamGoals < opponentGoals ? -0.3 : 0.0;

        return Math.Round(Math.Clamp(r, 3.0, 10.0), 1);
    }

    /// <summary>
    /// Rates every player who played and names the man of the match: the
    /// highest mark, the winning side breaking a tie.
    /// </summary>
    public static MatchStatistics Finish(MatchSide home, MatchSide away)
    {
        Rate(home, away);
        Rate(away, home);

        var lines = home.PlayerLines().Concat(away.PlayerLines()).ToList();

        var winner = home.Goals > away.Goals ? home.Team.Id : away.Goals > home.Goals ? away.Team.Id : Guid.Empty;
        var best = lines
            .Where(l => l.Rating is not null)
            .OrderByDescending(l => l.Rating)
            .ThenByDescending(l => l.TeamId == winner)
            .ThenByDescending(l => l.Goals)
            .FirstOrDefault();

        return new MatchStatistics(home.Stats, away.Stats, lines, best?.PlayerId);
    }

    private static void Rate(MatchSide side, MatchSide opponent)
    {
        foreach (var p in side.Players.Where(p => p.Stats.Minutes > 0))
            p.Stats.Rating = For(p.Stats, RoleFitness.LineOf(p.PlayedRole), side.Goals, opponent.Goals);
    }
}
