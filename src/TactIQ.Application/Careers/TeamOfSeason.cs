using System.Text.Json;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

/// <summary>
/// The league's team of the season, kept with the year's record as a short
/// JSON list: it is only ever read whole, beside the record it belongs to.
/// </summary>
public static class TeamOfSeason
{
    private sealed record Stored(string N, string T, int P, double R);

    public static string? Write(IReadOnlyList<SeasonAwards.Selected>? eleven) =>
        eleven is null || eleven.Count == 0
            ? null
            : JsonSerializer.Serialize(eleven.Select(s =>
                new Stored(s.Player.Name, s.Player.TeamName, (int)s.Position, s.Player.Rating)));

    public static IReadOnlyList<TeamOfSeasonPlayerDto>? Read(string? json)
    {
        if (string.IsNullOrEmpty(json))
            return null;

        try
        {
            return JsonSerializer.Deserialize<List<Stored>>(json)?
                .Select(s => new TeamOfSeasonPlayerDto(s.N, s.T, (Position)s.P, s.R))
                .ToList();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
