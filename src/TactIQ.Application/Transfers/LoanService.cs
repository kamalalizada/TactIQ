using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Transfers;

/// <summary>A player on loan, as the manager's club sees him.</summary>
public record LoanDto(
    Guid PlayerId,
    string Name,
    Position Position,
    int Age,
    int Overall,
    /// <summary>The club he plays for if lent out, the club that owns him if borrowed.</summary>
    string OtherClub,
    int Appearances);

/// <summary>Who the manager has out on loan and who he has borrowed.</summary>
public record LoansDto(IReadOnlyList<LoanDto> Lent, IReadOnlyList<LoanDto> Borrowed);

/// <summary>What became of a loan the manager asked for.</summary>
public record LoanResultDto(bool Agreed, string Message);

public record LoanRequest(Guid PlayerId);

public interface ILoanService
{
    Task<LoansDto> GetAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>Ask another club to lend him one of its players for the season.</summary>
    Task<LoanResultDto> BorrowAsync(string userId, Guid seasonId, Guid playerId, CancellationToken ct = default);

    /// <summary>Send one of his own players out to a club that will play him.</summary>
    Task<LoanResultDto> LendAsync(string userId, Guid seasonId, Guid playerId, CancellationToken ct = default);
}

/// <summary>
/// The manager's side of loans. The owning club answers at once, as it does a
/// bid: a reserve it lends, a player it counts on it keeps.
/// </summary>
public class LoanService(IAppDbContext db) : ILoanService
{
    public async Task<LoansDto> GetAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, ct);
        var clubId = season.UserTeamId
                     ?? throw new InvalidOperationException("İcarə üçün idarə etdiyiniz klub olmalıdır.");

        var players = await db.Players
            .AsNoTracking()
            .Include(p => p.Team)
            .Where(p => p.Team.SeasonId == seasonId
                        && p.LoanedFromTeamId != null
                        && (p.LoanedFromTeamId == clubId || p.TeamId == clubId))
            .ToListAsync(ct);

        var ownerIds = players.Select(p => p.LoanedFromTeamId!.Value).Distinct().ToList();
        var owners = await db.Teams
            .AsNoTracking()
            .Where(t => ownerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name, ct);

        LoanDto ToDto(Player p, string other) =>
            new(p.Id, p.Name, p.Position, p.Age, p.Overall, other, p.SeasonAppearances);

        return new LoansDto(
            players.Where(p => p.LoanedFromTeamId == clubId)
                .OrderByDescending(p => p.Overall)
                .Select(p => ToDto(p, p.Team.Name))
                .ToList(),
            players.Where(p => p.TeamId == clubId)
                .OrderByDescending(p => p.Overall)
                .Select(p => ToDto(p, owners.GetValueOrDefault(p.LoanedFromTeamId!.Value, "—")))
                .ToList());
    }

    public async Task<LoanResultDto> BorrowAsync(
        string userId, Guid seasonId, Guid playerId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, ct, tracked: true);
        var mine = await ManagedClubAsync(season, ct);
        var window = await OpenWindowAsync(season, ct);

        var player = await db.Players
            .Include(p => p.Team)
            .ThenInclude(t => t.Players)
            .FirstOrDefaultAsync(p => p.Id == playerId && p.Team.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("Oyunçu tapılmadı.");

        if (player.TeamId == mine.Id)
            throw new InvalidOperationException("Bu oyunçu artıq sizin klubunuzdadır.");

        if (SquadLimits.WhyCannotBuy(mine) is { } full)
            throw new InvalidOperationException(full);

        var owner = player.Team;

        if (Loans.WhyOwnerRefuses(player, owner) is { } refused)
            return new LoanResultDto(false, refused);

        Loans.Lend(player, owner, mine);
        db.Transfers.Add(Loans.Record(season, player, owner, mine, window));
        ElevenPicker.PickBest(owner);

        await db.SaveChangesAsync(ct);

        return new LoanResultDto(true, $"{player.Name} mövsümün sonunadək {owner.Name}-dən icarəyə gəldi.");
    }

    public async Task<LoanResultDto> LendAsync(
        string userId, Guid seasonId, Guid playerId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, ct, tracked: true);
        var window = await OpenWindowAsync(season, ct);

        var clubs = await db.Teams
            .Include(t => t.Players)
            .Where(t => t.SeasonId == seasonId)
            .ToListAsync(ct);

        var mine = clubs.FirstOrDefault(c => c.Id == season.UserTeamId)
                   ?? throw new InvalidOperationException("İcarə üçün idarə etdiyiniz klub olmalıdır.");

        var player = mine.Players.FirstOrDefault(p => p.Id == playerId)
                     ?? throw new KeyNotFoundException("Oyunçu sizin heyətinizdə tapılmadı.");

        if (player.IsOnLoan)
            throw new InvalidOperationException("İcarəyə götürdüyünüz oyunçunu başqasına verə bilməzsiniz.");

        if (player.Age > Loans.MaxAge)
            throw new InvalidOperationException($"İcarəyə yalnız {Loans.MaxAge} yaşa qədər oyunçular verilir.");

        if (SquadLimits.WhyCannotSell(mine, player) is { } kept)
            throw new InvalidOperationException(kept);

        if (Loans.Host(player, mine, clubs, season.UserTeamId) is not { } host)
            return new LoanResultDto(false, $"{player.Name}-i əsas heyətdə oynadacaq klub tapılmadı.");

        Loans.Lend(player, mine, host);
        db.Transfers.Add(Loans.Record(season, player, mine, host, window));
        ElevenPicker.PickBest(host);

        // Bids for him lapse: he is not the manager's to sell while he is away.
        foreach (var bid in await db.TransferOffers
                     .Where(o => o.SeasonId == seasonId && o.PlayerId == player.Id && o.Status == OfferStatus.Pending)
                     .ToListAsync(ct))
        {
            bid.Status = OfferStatus.Withdrawn;
            bid.ResponseReason = "Oyunçu icarəyə getdi.";
        }

        await db.SaveChangesAsync(ct);

        return new LoanResultDto(true, $"{player.Name} mövsümün sonunadək {host.Name}-ə icarəyə getdi.");
    }

    private async Task<TransferWindow> OpenWindowAsync(Season season, CancellationToken ct)
    {
        var totalWeeks = await Europe.SeasonCalendar.LengthAsync(db, season.Id, ct);

        if (!TransferWindowRules.IsOpen(season.CurrentWeek, totalWeeks))
            throw new InvalidOperationException("Transfer pəncərəsi bağlıdır.");

        return TransferWindowRules.At(season.CurrentWeek, totalWeeks);
    }

    private async Task<Season> OwnedSeasonAsync(
        string userId, Guid seasonId, CancellationToken ct, bool tracked = false)
    {
        var query = tracked ? db.Seasons : db.Seasons.AsNoTracking();
        return await query.FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct)
               ?? throw new KeyNotFoundException("Mövsüm tapılmadı.");
    }

    private async Task<Team> ManagedClubAsync(Season season, CancellationToken ct)
    {
        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("İcarə üçün idarə etdiyiniz klub olmalıdır.");

        return await db.Teams
                   .Include(t => t.Players)
                   .FirstOrDefaultAsync(t => t.Id == teamId, ct)
               ?? throw new KeyNotFoundException("Klub tapılmadı.");
    }
}
