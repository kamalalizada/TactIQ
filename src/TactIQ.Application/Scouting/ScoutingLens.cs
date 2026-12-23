using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Seasons;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Scouting;

/// <summary>
/// What the manager can see of the players in his save. He knows his own
/// squad, every club in his own league, and anyone a scout has reported on;
/// the rest he sees through an estimate. In God Mode there is nothing to hide.
/// </summary>
public sealed class ScoutingLens
{
    private readonly Guid? _clubId;
    private readonly string? _country;
    private readonly HashSet<Guid> _reported;
    private readonly Dictionary<Guid, int> _due;

    private ScoutingLens(Guid? clubId, string? country, HashSet<Guid> reported, Dictionary<Guid, int> due)
    {
        _clubId = clubId;
        _country = country;
        _reported = reported;
        _due = due;
    }

    /// <summary>A lens that shows everything as it is.</summary>
    public static ScoutingLens Clear { get; } = new(null, null, [], []);

    public bool HidesAnything => _clubId is not null;

    public static async Task<ScoutingLens> ForAsync(IAppDbContext db, Season season, CancellationToken ct)
    {
        if (season.GameMode != GameMode.ManagerMode || season.UserTeamId is not { } clubId)
            return Clear;

        var country = await db.Teams
            .AsNoTracking()
            .Where(t => t.Id == clubId)
            .Select(t => t.Country)
            .FirstOrDefaultAsync(ct);

        var reports = await db.ScoutReports
            .AsNoTracking()
            .Where(r => r.SeasonId == season.Id)
            .ToListAsync(ct);

        var ready = reports.Where(r => r.IsReadyAt(season.Year, season.CurrentWeek)).Select(r => r.PlayerId);
        var due = reports
            .Where(r => !r.IsReadyAt(season.Year, season.CurrentWeek))
            .ToDictionary(r => r.PlayerId, r => r.ReadyWeek);

        return new ScoutingLens(clubId, country, [.. ready], due);
    }

    /// <summary>Whether the manager sees this player, at this club, as he really is.</summary>
    public bool Knows(Player player, Team club) =>
        _clubId is null
        || club.Id == _clubId
        || player.LoanedFromTeamId == _clubId
        || club.Country == _country
        || _reported.Contains(player.Id);

    /// <summary>The week a report on him is due, while one is on its way.</summary>
    public int? DueWeek(Guid playerId) => _due.TryGetValue(playerId, out var week) ? week : null;

    /// <summary>The rating the manager sees.</summary>
    public int Overall(Player player, Team club) =>
        Knows(player, club) ? player.Overall : Scouting.Overall(player);

    /// <summary>The player as the manager sees him.</summary>
    public PlayerDto Show(Player player, Team club)
    {
        var dto = player.ToDto();
        if (Knows(player, club))
            return dto;

        int A(int value, int salt) => Scouting.Attribute(player, value, salt);

        return dto with
        {
            Overall = Scouting.Overall(player),
            Pace = A(player.Pace, 1),
            Shooting = A(player.Shooting, 2),
            Passing = A(player.Passing, 3),
            Dribbling = A(player.Dribbling, 4),
            Defending = A(player.Defending, 5),
            Physical = A(player.Physical, 6),
            Diving = A(player.Diving, 7),
            Handling = A(player.Handling, 8),
            Kicking = A(player.Kicking, 9),
            Reflexes = A(player.Reflexes, 10),
            Speed = A(player.Speed, 11),
            Positioning = A(player.Positioning, 12),
            IsEstimate = true
        };
    }

    /// <summary>A whole club as the manager sees it.</summary>
    public TeamDto Show(Team club)
    {
        var dto = club.ToDto();
        return HidesAnything
            ? dto with
            {
                Players = club.Players
                    .OrderBy(p => p.Position)
                    .ThenBy(p => p.ShirtNumber)
                    .Select(p => Show(p, club))
                    .ToList()
            }
            : dto;
    }
}
