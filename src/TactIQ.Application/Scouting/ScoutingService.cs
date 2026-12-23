using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Scouting;

/// <summary>A scout's report, done or on its way.</summary>
public record ScoutReportDto(
    Guid PlayerId,
    string PlayerName,
    bool IsReady,
    /// <summary>The week it is due, while it is on its way.</summary>
    int? DueWeek,
    /// <summary>His real rating, once the report is in.</summary>
    int? Overall,
    string? TeamName);

public record ScoutingDto(IReadOnlyList<ScoutReportDto> Reports, int Pending, int MaxPending, decimal Cost);

public record ScoutRequest(Guid PlayerId);

public interface IScoutingService
{
    Task<ScoutingDto> GetAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>Send a scout to watch a player; the report comes the week after next.</summary>
    Task<ScoutReportDto> SendAsync(string userId, Guid seasonId, Guid playerId, CancellationToken ct = default);
}

public class ScoutingService(IAppDbContext db) : IScoutingService
{
    public async Task<ScoutingDto> GetAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        var reports = await db.ScoutReports
            .AsNoTracking()
            .Where(r => r.SeasonId == seasonId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var ids = reports.Select(r => r.PlayerId).ToList();
        var players = await db.Players
            .AsNoTracking()
            .Include(p => p.Team)
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var list = reports.Select(r =>
        {
            var ready = r.IsReadyAt(season.Year, season.CurrentWeek);
            players.TryGetValue(r.PlayerId, out var player);
            return new ScoutReportDto(
                r.PlayerId,
                r.PlayerName,
                ready,
                ready ? null : r.ReadyWeek,
                ready ? player?.Overall : null,
                player?.Team.Name);
        }).ToList();

        return new ScoutingDto(list, list.Count(r => !r.IsReady), Scouting.MaxPending, Scouting.Cost);
    }

    public async Task<ScoutReportDto> SendAsync(
        string userId, Guid seasonId, Guid playerId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);

        if (season.GameMode != GameMode.ManagerMode || season.UserTeamId is not { } clubId)
            throw new InvalidOperationException("Skaut yalnız menecer rejimində göndərilir.");

        var club = await db.Teams.FirstAsync(t => t.Id == clubId, ct);

        var player = await db.Players
            .AsNoTracking()
            .Include(p => p.Team)
            .FirstOrDefaultAsync(p => p.Id == playerId && p.Team.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("Oyunçu tapılmadı.");

        var lens = await ScoutingLens.ForAsync(db, season, ct);
        if (lens.Knows(player, player.Team))
            throw new InvalidOperationException("Bu oyunçunu artıq tanıyırsınız.");

        if (lens.DueWeek(player.Id) is not null)
            throw new InvalidOperationException("Bu oyunçu üçün skaut artıq yoldadır.");

        var pending = await db.ScoutReports
            .Where(r => r.SeasonId == seasonId)
            .ToListAsync(ct);

        if (pending.Count(r => !r.IsReadyAt(season.Year, season.CurrentWeek)) >= Scouting.MaxPending)
            throw new InvalidOperationException(
                $"Eyni anda ən çoxu {Scouting.MaxPending} skaut hesabatı gözləyə bilər.");

        if (club.Budget < Scouting.Cost)
            throw new InvalidOperationException("Büdcəniz skaut göndərmək üçün kifayət etmir.");

        club.Budget -= Scouting.Cost;
        club.Ledger.Scouting += Scouting.Cost;

        // The scout watches him in the coming week's match and reports after
        // it: the report is in hand from the week after next.
        var report = new ScoutReport
        {
            Id = Guid.NewGuid(),
            SeasonId = seasonId,
            PlayerId = player.Id,
            PlayerName = player.Name,
            ReadyYear = season.Year,
            ReadyWeek = season.CurrentWeek + 1,
            CreatedAt = DateTime.UtcNow
        };

        db.ScoutReports.Add(report);
        await db.SaveChangesAsync(ct);

        return new ScoutReportDto(player.Id, player.Name, false, report.ReadyWeek, null, player.Team.Name);
    }

    private async Task<Season> OwnedSeasonAsync(string userId, Guid seasonId, bool tracked, CancellationToken ct)
    {
        var query = tracked ? db.Seasons : db.Seasons.AsNoTracking();
        return await query.FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct)
               ?? throw new KeyNotFoundException("Mövsüm tapılmadı.");
    }
}
