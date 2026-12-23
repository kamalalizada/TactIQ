using System.Text.Json;

namespace TactIQ.Application.Simulation;

/// <summary>
/// Turns a match's statistics into the JSON kept on the match row, and back.
/// One column rather than two tables: the numbers are only ever read whole,
/// for one match's page or a season's charts, never queried field by field.
/// </summary>
public static class MatchStatisticsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault
    };

    public static string? Write(MatchStatistics? statistics) =>
        statistics is null ? null : JsonSerializer.Serialize(statistics, Options);

    /// <summary>Null for a match from before statistics were kept, or one whose
    /// JSON cannot be read.</summary>
    public static MatchStatistics? Read(string? json)
    {
        if (string.IsNullOrEmpty(json))
            return null;

        try
        {
            return JsonSerializer.Deserialize<MatchStatistics>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
