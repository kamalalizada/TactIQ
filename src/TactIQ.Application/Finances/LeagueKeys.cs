namespace TactIQ.Application.Finances;

/// <summary>Reads a league key back into its country and tier; see <c>Leagues.Key</c>.</summary>
public static class LeagueKeys
{
    public static (string Country, int Division) Split(string league)
    {
        var space = league.LastIndexOf(' ');
        return space > 0 && int.TryParse(league[(space + 1)..], out var division)
            ? (league[..space], division)
            : (league, 1);
    }
}
