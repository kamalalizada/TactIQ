using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Finances;
using TactIQ.Application.Scouting;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Transfers;

public class TransferService(IAppDbContext db) : ITransferService
{
    public async Task<TransferWindowDto> GetWindowAsync(
        string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);
        var totalWeeks = await LeagueLengthAsync(seasonId, ct);

        var budget = season.UserTeamId is { } teamId
            ? await db.Teams.Where(t => t.Id == teamId).Select(t => t.Budget).FirstOrDefaultAsync(ct)
            : 0m;

        return new TransferWindowDto(
            TransferWindowRules.At(season.CurrentWeek, totalWeeks),
            TransferWindowRules.IsOpen(season.CurrentWeek, totalWeeks),
            season.CurrentWeek,
            TransferWindowRules.ClosesAfter(season.CurrentWeek, totalWeeks),
            TransferWindowRules.OpensAt(season.CurrentWeek, totalWeeks),
            budget);
    }

    public async Task<IReadOnlyList<MarketPlayerDto>> SearchMarketAsync(
        string userId, Guid seasonId, MarketQuery query, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);
        var club = await ManagedClubAsync(season, tracked: false, ct);

        var players = db.Players
            .AsNoTracking()
            .Include(p => p.Team)
            .Where(p => p.Team.SeasonId == seasonId && p.TeamId != club.Id);

        var shortlist = Shortlist.Read(season).ToHashSet();
        if (query.ShortlistOnly)
            players = players.Where(p => shortlist.Contains(p.Id));

        if (query.Position is { } position)
            players = players.Where(p => p.Position == position);

        // The manager filters on the rating he sees, which for a player no scout
        // has watched is an estimate up to a few points either side; the
        // database is asked wide and the list narrowed once it is priced.
        if (query.MinOverall is { } minOverall)
            players = players.Where(p => p.Overall >= minOverall - Scouting.Scouting.OverallError);

        if (query.MaxAge is { } maxAge)
            players = players.Where(p => p.Age <= maxAge);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // Managers type a surname in whatever case comes to hand, so the
            // match ignores it. ToLower translates to SQL on every provider,
            // where ILIKE would tie this layer to PostgreSQL.
            var term = query.Search.Trim().ToLowerInvariant();
            players = players.Where(p => p.Name.ToLower().Contains(term));
        }

        var take = Math.Clamp(query.Take, 1, 200);

        // Price is worked out from rating, age, position and the seller's
        // league, so it cannot be filtered in the database. Where a ceiling is
        // set, every candidate is priced first on a narrow projection, and only
        // those who fit are loaded whole. A cap on rating alone does not narrow
        // the list: a veteran keeper in the poorest league is cheap at any
        // rating, so the cap lets nearly everyone through. The page then fills
        // with the finest players in the game, every one is thrown away for
        // being too dear, and a manager on a budget is told the market is empty.
        //
        // The search still loads more than it returns, because the manager
        // filters and sorts on the rating he sees, which for an unscouted
        // player is an estimate a few points either side of the real one.
        var scanned = take * 3;

        if (query.MaxPrice is { } ceiling)
        {
            var reach = PlayerValuation.HighestRatingUnder(ceiling);

            var candidates = await players
                .Where(p => p.Overall <= reach)
                .Select(p => new { p.Id, p.Overall, p.Age, p.Position, p.Team.Country, p.Team.Division })
                .ToListAsync(ct);

            var affordable = candidates
                .Where(c => PlayerValuation.Of(
                    c.Overall, c.Age, c.Position, Leagues.Key(c.Country, c.Division)) <= ceiling)
                .OrderByDescending(c => c.Overall)
                .Take(scanned)
                .Select(c => c.Id)
                .ToList();

            players = players.Where(p => affordable.Contains(p.Id));
        }

        var found = await players
            .OrderByDescending(p => p.Overall)
            .Take(scanned)
            .ToListAsync(ct);

        var bidOn = await PendingOfferPlayerIdsAsync(seasonId, club.Id, ct);
        var squads = await SellingSquadsAsync(seasonId, ct);
        var lens = await ScoutingLens.ForAsync(db, season, ct);

        return found
            .Select(p => ToMarketDto(p, club, bidOn.Contains(p.Id), squads, lens) with
            {
                IsShortlisted = shortlist.Contains(p.Id)
            })
            .Where(dto => query.MaxPrice is not { } maxPrice || dto.Value <= maxPrice)
            .Where(dto => query.MinOverall is not { } least || dto.Overall >= least)
            .OrderByDescending(dto => dto.Overall)
            .Take(take)
            .ToList();
    }

    public async Task<IReadOnlyList<Guid>> GetShortlistAsync(
        string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);
        return Shortlist.Read(season);
    }

    public async Task<IReadOnlyList<Guid>> SetShortlistedAsync(
        string userId, Guid seasonId, Guid playerId, bool shortlisted, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);

        if (shortlisted)
        {
            var club = await ManagedClubAsync(season, tracked: false, ct);
            var player = await db.Players.AsNoTracking()
                .Include(p => p.Team)
                .FirstOrDefaultAsync(p => p.Id == playerId && p.Team.SeasonId == seasonId, ct)
                ?? throw new KeyNotFoundException("Oyunçu tapılmadı.");

            if (player.TeamId == club.Id)
                throw new InvalidOperationException("Öz oyunçunuzu izləmə siyahısına əlavə etmək olmaz.");

            Shortlist.Add(season, playerId);
        }
        else
        {
            Shortlist.Remove(season, playerId);
        }

        await db.SaveChangesAsync(ct);
        return Shortlist.Read(season);
    }

    public async Task<IReadOnlyList<TransferOfferDto>> GetOffersAsync(
        string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);
        var club = await ManagedClubAsync(season, tracked: false, ct);

        var offers = await db.TransferOffers
            .AsNoTracking()
            .Include(o => o.Player)
            .ThenInclude(p => p.Team)
            .Where(o => o.SeasonId == seasonId && (o.FromTeamId == club.Id || o.ToTeamId == club.Id))
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);

        return await ToOfferDtosAsync(offers, club.Id, ct, await ScoutingLens.ForAsync(db, season, ct));
    }

    public async Task<IReadOnlyList<TransferDto>> GetHistoryAsync(
        string userId, Guid seasonId, CancellationToken ct = default)
    {
        await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        return await db.Transfers
            .AsNoTracking()
            .Where(t => t.SeasonId == seasonId)
            .OrderByDescending(t => t.CompletedAt)
            .Select(t => new TransferDto(
                t.Id, t.PlayerId, t.PlayerName, t.FromTeamName, t.ToTeamName,
                t.Amount, t.Week, t.Window, t.CompletedAt, t.Year, t.IsLoan))
            .ToListAsync(ct);
    }

    public async Task<TransferOfferDto> MakeOfferAsync(
        string userId, Guid seasonId, MakeOfferRequest request, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);
        var buyer = await ManagedClubAsync(season, tracked: true, ct);

        await EnsureWindowOpenAsync(season, ct);

        if (request.Amount <= 0)
            throw new InvalidOperationException("Təklif sıfırdan böyük olmalıdır.");

        var player = await db.Players
            .Include(p => p.Team)
            .ThenInclude(t => t.Players)
            .FirstOrDefaultAsync(p => p.Id == request.PlayerId && p.Team.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("Oyunçu tapılmadı.");

        if (player.TeamId == buyer.Id)
            throw new InvalidOperationException("Bu oyunçu artıq sizin klubunuzdadır.");

        if (player.IsOnLoan)
            throw new InvalidOperationException("Oyunçu icarədədir, onu bu mövsüm almaq olmaz.");

        if (request.Amount > buyer.Budget)
            throw new InvalidOperationException("Büdcəniz bu təklif üçün kifayət etmir.");

        if (SquadLimits.WhyCannotBuy(buyer) is { } full)
            throw new InvalidOperationException(full);

        if (SquadLimits.WhyCannotSell(player.Team, player) is { } kept)
            throw new InvalidOperationException(kept);

        var alreadyBidding = await db.TransferOffers.AnyAsync(
            o => o.SeasonId == seasonId
                 && o.PlayerId == player.Id
                 && o.ToTeamId == buyer.Id
                 && o.Status == OfferStatus.Pending,
            ct);

        if (alreadyBidding)
            throw new InvalidOperationException("Bu oyunçu üçün artıq gözləyən təklifiniz var.");

        var offer = new TransferOffer
        {
            Id = Guid.NewGuid(),
            SeasonId = seasonId,
            PlayerId = player.Id,
            FromTeamId = player.TeamId,
            ToTeamId = buyer.Id,
            Amount = request.Amount,
            Status = OfferStatus.Pending,
            WeekMade = season.CurrentWeek,
            CreatedAt = DateTime.UtcNow
        };

        db.TransferOffers.Add(offer);

        // The selling club answers at once. A manager who had to wait a week to
        // hear back could not plan the rest of the window around the answer.
        var verdict = AiTransferPolicy.ConsiderOffer(player, player.Team, request.Amount);

        if (verdict.Accepted)
        {
            await CompleteAsync(offer, player, season, ct);
        }
        else
        {
            offer.Status = OfferStatus.Rejected;
            offer.ResponseReason = verdict.Reason;
            await db.SaveChangesAsync(ct);
        }

        offer.Player = player;

        return (await ToOfferDtosAsync([offer], buyer.Id, ct))[0];
    }

    public async Task<TransferOfferDto> RespondToOfferAsync(
        string userId, Guid seasonId, Guid offerId, bool accept, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);
        var club = await ManagedClubAsync(season, tracked: true, ct);

        var offer = await db.TransferOffers
            .Include(o => o.Player)
            .FirstOrDefaultAsync(o => o.Id == offerId && o.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("Təklif tapılmadı.");

        if (offer.FromTeamId != club.Id)
            throw new InvalidOperationException("Bu təklif sizin klubunuza aid deyil.");

        if (!offer.IsOpen)
            throw new InvalidOperationException("Bu təklif artıq cavablandırılıb.");

        if (!accept)
        {
            offer.Status = OfferStatus.Rejected;
            offer.ResponseReason = "Klub təklifi rədd etdi.";
            await db.SaveChangesAsync(ct);

            return (await ToOfferDtosAsync([offer], club.Id, ct))[0];
        }

        await EnsureWindowOpenAsync(season, ct);

        var player = await db.Players
            .Include(p => p.Team)
            .ThenInclude(t => t.Players)
            .FirstAsync(p => p.Id == offer.PlayerId, ct);

        if (SquadLimits.WhyCannotSell(player.Team, player) is { } kept)
            throw new InvalidOperationException(kept);

        await CompleteAsync(offer, player, season, ct);

        return (await ToOfferDtosAsync([offer], club.Id, ct))[0];
    }

    public async Task<TransferOfferDto> WithdrawOfferAsync(
        string userId, Guid seasonId, Guid offerId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);
        var club = await ManagedClubAsync(season, tracked: false, ct);

        var offer = await db.TransferOffers
            .Include(o => o.Player)
            .FirstOrDefaultAsync(o => o.Id == offerId && o.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("Təklif tapılmadı.");

        if (offer.ToTeamId != club.Id)
            throw new InvalidOperationException("Bu təklifi siz göndərməmisiniz.");

        if (!offer.IsOpen)
            throw new InvalidOperationException("Bu təklif artıq cavablandırılıb.");

        offer.Status = OfferStatus.Withdrawn;
        await db.SaveChangesAsync(ct);

        return (await ToOfferDtosAsync([offer], club.Id, ct))[0];
    }

    /// <summary>
    /// Moves the player, pays the fee and writes the move into the record.
    ///
    /// A player arriving at a new club has no place in its shape yet: he is a
    /// substitute until the manager picks him, which is why the shirt and the
    /// slot are cleared rather than carried across.
    /// </summary>
    private async Task CompleteAsync(
        TransferOffer offer, Player player, Season season, CancellationToken ct)
    {
        // Only the club he plays for and belongs to can sell him: a player
        // away on loan, or one borrowed, would go home at the summer and leave
        // the money behind.
        if (player.IsOnLoan)
            throw new InvalidOperationException("Oyunçu icarədədir, onu satmaq olmaz.");
        if (player.TeamId != offer.FromTeamId)
            throw new InvalidOperationException("Oyunçu artıq bu klubda deyil.");

        var seller = await db.Teams.FirstAsync(t => t.Id == offer.FromTeamId, ct);
        var buyer = await db.Teams.FirstAsync(t => t.Id == offer.ToTeamId, ct);

        seller.Budget += offer.Amount;
        buyer.Budget -= offer.Amount;
        seller.Ledger.Sales += offer.Amount;
        buyer.Ledger.Purchases += offer.Amount;

        player.TeamId = buyer.Id;
        player.LeaveLineup();
        Contracts.Sign(player, buyer.LeagueKey);

        var totalWeeks = await LeagueLengthAsync(season.Id, ct);

        db.Transfers.Add(new Transfer
        {
            Id = Guid.NewGuid(),
            SeasonId = season.Id,
            PlayerId = player.Id,
            PlayerName = player.Name,
            FromTeamId = seller.Id,
            FromTeamName = seller.Name,
            ToTeamId = buyer.Id,
            ToTeamName = buyer.Name,
            Amount = offer.Amount,
            Week = season.CurrentWeek,
            Year = season.Year,
            Window = TransferWindowRules.At(season.CurrentWeek, totalWeeks),
            CompletedAt = DateTime.UtcNow
        });

        offer.Status = OfferStatus.Accepted;
        offer.ResponseReason = null;

        // Every other bid for this player is dead the moment he moves.
        var others = await db.TransferOffers
            .Where(o => o.SeasonId == season.Id
                        && o.PlayerId == player.Id
                        && o.Id != offer.Id
                        && o.Status == OfferStatus.Pending)
            .ToListAsync(ct);

        foreach (var other in others)
        {
            other.Status = OfferStatus.Rejected;
            other.ResponseReason = "Oyunçu başqa kluba keçdi.";
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task EnsureWindowOpenAsync(Season season, CancellationToken ct)
    {
        var totalWeeks = await LeagueLengthAsync(season.Id, ct);

        if (!TransferWindowRules.IsOpen(season.CurrentWeek, totalWeeks))
            throw new InvalidOperationException("Transfer pəncərəsi bağlıdır.");
    }

    // ---- shared

    /// <summary>
    /// How long the league season runs, which is what the window calendar is
    /// measured against. A save always has a domestic league; a cup does not
    /// have weeks in the same sense.
    /// </summary>
    private Task<int> LeagueLengthAsync(Guid seasonId, CancellationToken ct) =>
        // The season's length, play-off weeks included, as the computer
        // clubs' market reads it.
        Europe.SeasonCalendar.LengthAsync(db, seasonId, ct);

    private static MarketPlayerDto ToMarketDto(
        Player player, Team buyer, bool hasPendingOffer, IReadOnlyDictionary<Guid, SquadShape> squads,
        ScoutingLens lens)
    {
        var value = PlayerValuation.Of(player, player.Team.LeagueKey);
        var seen = lens.Show(player, player.Team);

        // A player can be looked at even when he cannot be bought, so the
        // reason travels with him rather than removing him from the list.
        var seller = squads.GetValueOrDefault(player.TeamId);

        var unavailable =
            (player.IsOnLoan ? "Oyunçu icarədədir." : null)
            ?? (seller.Size > 0 ? seller.WhyCannotSell(player.Position) : null)
            ?? SquadLimits.WhyCannotBuy(buyer)
            ?? (buyer.Budget < value ? "Büdcəniz bu oyunçu üçün kifayət etmir." : null);

        return new MarketPlayerDto(
            player.Id, player.Name, player.Position, player.Role, player.Age, player.Nationality,
            seen.Overall, seen.Pace, seen.Shooting, seen.Passing,
            seen.Dribbling, seen.Defending, seen.Physical,
            player.TeamId, player.Team.Name, player.Team.LogoUrl,
            value, hasPendingOffer, unavailable,
            Wages.WeeklyFor(player, buyer.LeagueKey),
            LoanBlock(player, buyer, seller),
            seen.IsEstimate,
            lens.DueWeek(player.Id));
    }

    /// <summary>
    /// Why the manager cannot ask for him on loan, or null if he can ask. The
    /// owning club's own answer, which turns on its squad, comes when he asks.
    /// </summary>
    private static string? LoanBlock(Player player, Team buyer, SquadShape seller)
    {
        if (player.IsOnLoan)
            return "Oyunçu artıq icarədədir.";

        if (player.Age > Loans.MaxAge)
            return $"İcarəyə yalnız {Loans.MaxAge} yaşa qədər oyunçular verilir.";

        if (seller.Size > 0 && !seller.IsReserve(player.Overall))
            return "Klubu onu əsas heyətdə görür və icarəyə vermir.";

        if (seller.Size > 0 && seller.WhyCannotSell(player.Position) is { } thin)
            return thin;

        return SquadLimits.WhyCannotBuy(buyer);
    }

    /// <summary>
    /// How big each club's squad is, and how many it has in each line, so a
    /// whole market listing can be checked against the selling limits without
    /// loading every squad in the season.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, SquadShape>> SellingSquadsAsync(
        Guid seasonId, CancellationToken ct)
    {
        var counts = await db.Players
            .AsNoTracking()
            .Where(p => p.Team.SeasonId == seasonId)
            .GroupBy(p => new { p.TeamId, p.Position })
            .Select(g => new
            {
                g.Key.TeamId,
                g.Key.Position,
                Count = g.Count(),
                Total = g.Sum(p => p.Overall),
                Best = g.Max(p => p.Overall)
            })
            .ToListAsync(ct);

        return counts
            .GroupBy(c => c.TeamId)
            .ToDictionary(
                g => g.Key,
                g => new SquadShape(
                    g.Sum(c => c.Count),
                    g.ToDictionary(c => c.Position, c => c.Count),
                    g.Max(c => c.Best),
                    g.Sum(c => (double)c.Total) / Math.Max(1, g.Sum(c => c.Count))));
    }

    /// <summary>A club's squad reduced to the numbers the selling limits need.</summary>
    private readonly record struct SquadShape(
        int Size, IReadOnlyDictionary<Position, int> ByLine, int Best = 0, double Average = 0)
    {
        /// <summary>The same test as <see cref="AiTransferPolicy.IsReserve"/>, from the numbers alone.</summary>
        public bool IsReserve(int overall) =>
            overall < Best - AiTransferPolicy.StarMargin && overall < Average;

        public string? WhyCannotSell(Position position)
        {
            if (Size <= SquadLimits.MinimumSquad)
                return $"Satan klubun heyətində {SquadLimits.MinimumSquad} oyunçudan az qala bilməz.";

            var left = ByLine.GetValueOrDefault(position) - 1;
            var floor = SquadLimits.FloorFor(position);

            return left < floor
                ? $"Satan klubda bu mövqedə ən azı {floor} oyunçu qalmalıdır."
                : null;
        }
    }

    private async Task<HashSet<Guid>> PendingOfferPlayerIdsAsync(
        Guid seasonId, Guid buyerId, CancellationToken ct)
    {
        var ids = await db.TransferOffers
            .AsNoTracking()
            .Where(o => o.SeasonId == seasonId
                        && o.ToTeamId == buyerId
                        && o.Status == OfferStatus.Pending)
            .Select(o => o.PlayerId)
            .ToListAsync(ct);

        return [.. ids];
    }

    /// <summary>Names the clubs on each offer in one pass, rather than per row.</summary>
    private async Task<IReadOnlyList<TransferOfferDto>> ToOfferDtosAsync(
        IReadOnlyCollection<TransferOffer> offers, Guid managedClubId, CancellationToken ct,
        ScoutingLens? lens = null)
    {
        if (offers.Count == 0)
            return [];

        var clubIds = offers
            .SelectMany(o => new[] { o.FromTeamId, o.ToTeamId })
            .Distinct()
            .ToList();

        var clubs = await db.Teams
            .AsNoTracking()
            .Where(t => clubIds.Contains(t.Id))
            .Select(t => new { t.Id, t.Name, t.Country, t.Division })
            .ToListAsync(ct);

        var names = clubs.ToDictionary(t => t.Id, t => t.Name);

        // A player is priced in the league of the club selling him.
        var leagues = clubs.ToDictionary(t => t.Id, t => Leagues.Key(t.Country, t.Division));

        return offers
            .Select(o => new TransferOfferDto(
                o.Id,
                o.PlayerId,
                o.Player.Name,
                o.Player.Position,
                lens is not null && o.Player.Team is not null
                    ? lens.Overall(o.Player, o.Player.Team)
                    : o.Player.Overall,
                o.Player.Age,
                PlayerValuation.Of(o.Player, leagues.GetValueOrDefault(o.FromTeamId)),
                o.FromTeamId,
                names.GetValueOrDefault(o.FromTeamId, "—"),
                o.ToTeamId,
                names.GetValueOrDefault(o.ToTeamId, "—"),
                o.Amount,
                o.Status,
                o.WeekMade,
                o.ResponseReason,
                o.FromTeamId == managedClubId))
            .ToList();
    }

    private async Task<Season> OwnedSeasonAsync(
        string userId, Guid seasonId, bool tracked, CancellationToken ct)
    {
        var query = tracked ? db.Seasons : db.Seasons.AsNoTracking();

        return await query.FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct)
               ?? throw new KeyNotFoundException("Mövsüm tapılmadı.");
    }

    /// <summary>
    /// The club the manager runs. Transfers are something a manager does, so
    /// there is nothing to do here in God Mode.
    /// </summary>
    private async Task<Team> ManagedClubAsync(Season season, bool tracked, CancellationToken ct)
    {
        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Transfer üçün idarə etdiyiniz klub olmalıdır.");

        var query = tracked ? db.Teams : db.Teams.AsNoTracking();

        return await query
                   .Include(t => t.Players)
                   .FirstOrDefaultAsync(t => t.Id == teamId, ct)
               ?? throw new KeyNotFoundException("Idarə etdiyiniz klub tapılmadı.");
    }
}
