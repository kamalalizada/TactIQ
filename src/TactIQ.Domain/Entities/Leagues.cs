namespace TactIQ.Domain.Entities;

/// <summary>How a league is named for the tables that price it.</summary>
public static class Leagues
{
    /// <summary>"England" for the top flight, "England 2" for the tier below it.</summary>
    public static string Key(string country, int division) =>
        division <= 1 ? country : $"{country} {division}";
}
