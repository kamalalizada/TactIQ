using System.Text.Json;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Transfers;

/// <summary>
/// The players the manager is watching on the market: his own list, kept on
/// the season as JSON so it is the same on every device and stays with the
/// save from year to year. It decides nothing in the game; the market only
/// marks the players on it and can show them alone.
/// </summary>
public static class Shortlist
{
    /// <summary>The longest list a manager can keep.</summary>
    public const int MaximumPlayers = 30;

    public static IReadOnlyList<Guid> Read(Season season)
    {
        if (string.IsNullOrEmpty(season.ShortlistJson))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(season.ShortlistJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>Puts the player on the list; one already there stays where he is.</summary>
    public static void Add(Season season, Guid playerId)
    {
        var ids = Read(season).ToList();
        if (ids.Contains(playerId))
            return;

        if (ids.Count >= MaximumPlayers)
            throw new InvalidOperationException(
                $"İzləmə siyahısında ən çox {MaximumPlayers} oyunçu ola bilər. Əvvəlcə birini çıxarın.");

        ids.Add(playerId);
        Write(season, ids);
    }

    public static void Remove(Season season, Guid playerId) =>
        Write(season, Read(season).Where(id => id != playerId).ToList());

    private static void Write(Season season, List<Guid> ids) =>
        season.ShortlistJson = ids.Count == 0 ? null : JsonSerializer.Serialize(ids);
}
