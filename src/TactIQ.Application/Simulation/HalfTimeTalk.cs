namespace TactIQ.Application.Simulation;

/// <summary>What a manager says in the dressing room at half-time. Not stored.</summary>
public enum TalkTone
{
    Calm = 0,
    Encourage = 1,
    Demand = 2
}

/// <summary>
/// The half-time team talk: a tone, read against the score, gives every
/// player of the side a small lift or a small weight for the second half.
/// A calm word suits a side in front, encouragement a side level or behind,
/// and a hard word lifts a side chasing the game most but sits badly on one
/// already winning.
/// </summary>
public static class HalfTimeTalk
{
    public enum Standing
    {
        Ahead,
        Level,
        Behind
    }

    /// <summary>The minute after which the dressing room is reached.</summary>
    public const int Minute = 45;

    public static Standing Of(int ownGoals, int theirGoals) =>
        ownGoals > theirGoals ? Standing.Ahead : ownGoals < theirGoals ? Standing.Behind : Standing.Level;

    /// <summary>The talk's effect on every attribute for the second half, in percent.</summary>
    public static int Percent(TalkTone tone, Standing standing) => (tone, standing) switch
    {
        (TalkTone.Calm, Standing.Ahead) => 2,
        (TalkTone.Calm, Standing.Level) => 1,
        (TalkTone.Calm, Standing.Behind) => -1,
        (TalkTone.Encourage, Standing.Ahead) => 0,
        (TalkTone.Encourage, Standing.Level) => 2,
        (TalkTone.Encourage, Standing.Behind) => 2,
        (TalkTone.Demand, Standing.Ahead) => -2,
        (TalkTone.Demand, Standing.Level) => 1,
        (TalkTone.Demand, Standing.Behind) => 3,
        _ => 0
    };

    /// <summary>The tone a computer manager picks: the one that suits the score best.</summary>
    public static TalkTone Best(Standing standing) => standing switch
    {
        Standing.Ahead => TalkTone.Calm,
        Standing.Level => TalkTone.Encourage,
        _ => TalkTone.Demand
    };

    /// <summary>
    /// Gives the talk to the whole squad, the bench included: they were all in
    /// the room. A captain on the pitch halves the harm of a talk that misjudges the mood.
    /// </summary>
    public static int Give(MatchSide side, TalkTone tone, int ownGoals, int theirGoals)
    {
        var percent = Percent(tone, Of(ownGoals, theirGoals));
        if (Captaincy.OnPitch(side))
            percent = Captaincy.Steadied(percent);
        foreach (var player in side.Players)
            player.Talk = 1 + percent / 100.0;
        return percent;
    }

    public static string Label(TalkTone tone) => tone switch
    {
        TalkTone.Calm => "Sakit danış",
        TalkTone.Encourage => "Ruhlandır",
        _ => "Daha çox tələb et"
    };

    public static string Hint(TalkTone tone) => tone switch
    {
        TalkTone.Calm => "Öndə olanda diqqəti saxlayır; geridə olanda oyunçuları rahatlaşdırır.",
        TalkTone.Encourage => "Hesab bərabər olanda və ya geridə olanda kömək edir.",
        _ => "Geridə olanda ən çox təsir edir; öndə olanda oyunçuları sıxır."
    };
}
