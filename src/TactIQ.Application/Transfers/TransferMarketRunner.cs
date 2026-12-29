using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Finances;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Transfers;

/// <summary>
/// The business the rest of the league does while the window is open.
///
/// Without this the market would be a shop the manager visits alone: every
/// other squad would stay exactly as it was seeded, and a club that sold its
/// best player would simply be weaker for ever. Here the computer's clubs buy
/// from each other and bid for the manager's players, so the league shifts
/// underneath him and a window has consequences he did not choose.
/// </summary>
public class TransferMarketRunner(IAppDbContext db)
{
    // How busy the computer's clubs are. In each pass every club gets one
    // chance to act; the summer window runs three passes at once, since its
    // business is done before the first match, and each winter week one.
    private const int SummerPasses = 3;
    private const int WinterPasses = 1;
    private const double SummerAppetite = 0.6;
    private const double WinterAppetite = 0.3;

    /// <summary>The most a computer club signs in one window.</summary>
    private const int SigningsPerWindow = 3;

    /// <summary>
    /// A club picks among the best few who fit, so the whole league does not
    /// chase the same player.
    /// </summary>
    private const int ShortList = 3;

    /// <summary>Bids sent to the manager in one window week.</summary>
    private const int ApproachesPerWeek = 2;

    /// <summary>
    /// A club only bids with money it can spare, so one signing does not leave
    /// it unable to do anything else all season.
    /// </summary>
    private const decimal ShareOfBudgetPerDeal = 0.6m;

    public async Task RunWeekAsync(Season season, int totalWeeks, Random random, CancellationToken ct)
    {
        if (!TransferWindowRules.IsOpen(season.CurrentWeek, totalWeeks))
        {
            await ExpireOpenOffersAsync(season, ct);
            return;
        }

        var clubs = await db.Teams
            .Include(t => t.Players)
            .Where(t => t.SeasonId == season.Id)
            .ToListAsync(ct);

        if (clubs.Count < 2)
            return;

        var window = TransferWindowRules.At(season.CurrentWeek, totalWeeks);

        var weeksLeft = Math.Max(1, totalWeeks - season.CurrentWeek);
        await DoBusinessBetweenClubsAsync(season, clubs, window, weeksLeft, random, ct);
        await ApproachTheManagerAsync(season, clubs, random, ct);

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// The computer's clubs trade among themselves. Each one that acts looks at
    /// what it needs most — cover for a thin line, a successor for an ageing
    /// starter, or an upgrade where its eleven is weakest — and pays the asking
    /// price for one of the best few players who fit and whom it can afford.
    /// A signing goes straight into the side if he is good enough, and the
    /// club that sold him fills the gap. A club keeps the players it is built
    /// around, a regular does not step down to a clearly weaker side, and
    /// nobody is sold twice in one window. A club does not take on a wage it
    /// cannot pay for the rest of the season.
    ///
    /// A new save's first summer is left alone: its squads are this summer's
    /// real ones, with the window's business already done.
    /// </summary>
    private async Task DoBusinessBetweenClubsAsync(
        Season season, List<Team> clubs, TransferWindow window, int weeksLeft, Random random, CancellationToken ct)
    {
        if (window == TransferWindow.Summer && !await db.SeasonRecords.AnyAsync(r => r.SeasonId == season.Id, ct))
            return;

        var ai = clubs.Where(c => c.Id != season.UserTeamId).ToList();
        if (ai.Count < 2)
            return;

        var windowMoves = await db.Transfers
            .Where(t => t.SeasonId == season.Id && t.Year == season.Year && t.Window == window)
            .Select(t => new { t.ToTeamId, t.FromTeamId, t.PlayerId, t.IsLoan })
            .ToListAsync(ct);

        var signed = windowMoves.GroupBy(m => m.ToTeamId).ToDictionary(g => g.Key, g => g.Count());

        // A player who has just moved is not sold on in the same window.
        var moved = windowMoves.Select(m => m.PlayerId).ToHashSet();

        if (window == TransferWindow.Summer)
        {
            var lent = windowMoves.Where(m => m.IsLoan).Select(m => m.FromTeamId).ToHashSet();
            LendYoungsters(season, ai, lent, moved, random);
        }

        var (passes, appetite) = window == TransferWindow.Summer
            ? (SummerPasses, SummerAppetite)
            : (WinterPasses, WinterAppetite);

        for (var pass = 0; pass < passes; pass++)
        {
            foreach (var buyer in ai.OrderBy(_ => random.Next()).ToList())
            {
                // A regular out for months cannot wait for the summer: in the
                // winter that club always goes looking for his replacement.
                var urgent = window == TransferWindow.Winter ? AiTransferPolicy.UrgentNeed(buyer) : null;
                if ((urgent is null && random.NextDouble() >= appetite)
                    || signed.GetValueOrDefault(buyer.Id) >= SigningsPerWindow)
                    continue;

                if ((urgent ?? AiTransferPolicy.NeedOf(buyer, random)) is not { } need)
                    continue;

                var spend = buyer.Budget * ShareOfBudgetPerDeal;

                // Cheap tests first: most players fail on position or quality.
                var shortList = ai
                    .Where(seller => seller.Id != buyer.Id)
                    .SelectMany(seller => seller.Players.Select(p => (Seller: seller, Player: p)))
                    .Where(x => x.Player.Position == need.Line
                                && x.Player.Overall >= need.MinOverall
                                && x.Player.Age <= need.MaxAge
                                && !moved.Contains(x.Player.Id)
                                && !x.Player.IsOnLoan)
                    .Where(x => !AiTransferPolicy.IsKeyPlayer(x.Player, x.Seller)
                                && AiTransferPolicy.WouldJoin(x.Player, x.Seller, buyer)
                                && SquadLimits.CanSell(x.Seller, x.Player)
                                && AiTransferPolicy.AskingPrice(x.Player, x.Seller) <= spend
                                && AiTransferPolicy.CanAffordWages(
                                    buyer, x.Player, AiTransferPolicy.AskingPrice(x.Player, x.Seller), weeksLeft))
                    .OrderByDescending(x => x.Player.Overall)
                    .Take(ShortList)
                    .ToList();

                if (shortList.Count == 0)
                    continue;

                var (seller, player) = shortList[random.Next(shortList.Count)];
                var fee = AiTransferPolicy.BidFor(player, seller, buyer, random);

                Move(season, player, seller, buyer, fee, window);
                moved.Add(player.Id);
                ElevenPicker.PickBest(buyer);
                ElevenPicker.PickBest(seller);
                signed[buyer.Id] = signed.GetValueOrDefault(buyer.Id) + 1;
            }
        }
    }

    /// <summary>
    /// Clubs come in for the manager's players. The bid is left open: it is his
    /// to answer, which is the whole point of it.
    /// </summary>
    private async Task ApproachTheManagerAsync(
        Season season, List<Team> clubs, Random random, CancellationToken ct)
    {
        if (season.UserTeamId is not { } userTeamId)
            return;

        var mine = clubs.FirstOrDefault(c => c.Id == userTeamId);
        if (mine is null)
            return;

        var alreadyWanted = await db.TransferOffers
            .Where(o => o.SeasonId == season.Id
                        && o.FromTeamId == userTeamId
                        && o.Status == OfferStatus.Pending)
            .Select(o => o.PlayerId)
            .ToListAsync(ct);

        // What the manager paid this year for the players he bought: no club
        // bids more than that before the summer (AiTransferPolicy.ResaleBid).
        var paidThisYear = (await db.Transfers
                .Where(t => t.SeasonId == season.Id
                            && t.Year == season.Year
                            && t.ToTeamId == userTeamId
                            && !t.IsLoan)
                .Select(t => new { t.PlayerId, t.Amount })
                .ToListAsync(ct))
            .GroupBy(t => t.PlayerId)
            .ToDictionary(g => g.Key, g => g.Min(t => t.Amount));

        var suitors = clubs
            .Where(c => c.Id != userTeamId && SquadLimits.CanBuy(c))
            .OrderBy(_ => random.Next())
            .ToList();

        // A player who has asked to leave draws a bid every week from a club
        // he would play for, on top of the ordinary approaches.
        foreach (var unsettled in mine.Players
                     .Where(p => p.HasRequestedTransfer
                                 && !alreadyWanted.Contains(p.Id)
                                 && !p.IsOnLoan
                                 && SquadLimits.CanSell(mine, p))
                     .OrderByDescending(p => p.Overall)
                     .ToList())
        {
            var suitor = suitors.FirstOrDefault(c =>
                TransferRequests.Tempts(unsettled, c)
                && AiTransferPolicy.AskingPrice(unsettled, mine) <= c.Budget);

            if (suitor is null)
                continue;

            Offer(season, mine, suitor, unsettled, paidThisYear, random);
            alreadyWanted.Add(unsettled.Id);
        }

        var sent = 0;

        foreach (var suitor in suitors)
        {
            if (sent >= ApproachesPerWeek)
                break;

            var wanted = mine.Players
                .Where(p => !alreadyWanted.Contains(p.Id)
                            && !p.IsOnLoan
                            && SquadLimits.CanSell(mine, p)
                            && AiTransferPolicy.Wants(p, suitor)
                            && AiTransferPolicy.AskingPrice(p, mine) <= suitor.Budget)
                .OrderByDescending(p => p.Overall)
                .FirstOrDefault();

            if (wanted is null)
                continue;

            Offer(season, mine, suitor, wanted, paidThisYear, random);
            alreadyWanted.Add(wanted.Id);
            sent++;
        }
    }

    /// <summary>A computer club's bid for one of the manager's players, left for him to answer.</summary>
    private void Offer(
        Season season, Team mine, Team suitor, Player player,
        IReadOnlyDictionary<Guid, decimal> paidThisYear, Random random) =>
        db.TransferOffers.Add(new TransferOffer
        {
            Id = Guid.NewGuid(),
            SeasonId = season.Id,
            PlayerId = player.Id,
            FromTeamId = mine.Id,
            ToTeamId = suitor.Id,
            Amount = AiTransferPolicy.ResaleBid(
                AiTransferPolicy.BidFor(player, mine, suitor, random),
                paidThisYear.TryGetValue(player.Id, out var paid) ? paid : null),
            Status = OfferStatus.Pending,
            WeekMade = season.CurrentWeek,
            CreatedAt = DateTime.UtcNow
        });

    /// <summary>
    /// Each computer club may send one young reserve out for the season to a
    /// club whose eleven he would walk into, so its youngsters play and grow
    /// rather than sit. A club that has lent one this summer lends no more.
    /// </summary>
    private void LendYoungsters(
        Season season, List<Team> ai, HashSet<Guid> lentAlready, HashSet<Guid> moved, Random random)
    {
        foreach (var owner in ai.OrderBy(_ => random.Next()).ToList())
        {
            if (lentAlready.Contains(owner.Id) || random.NextDouble() >= Loans.AiChance)
                continue;

            var youngster = owner.Players
                .Where(p => p.Age <= Loans.AiMaxAge
                            && p.Overall >= Loans.AiMinOverall
                            && !p.IsStarter
                            && !moved.Contains(p.Id)
                            && Loans.WhyOwnerRefuses(p, owner) is null)
                .OrderByDescending(p => p.Overall)
                .FirstOrDefault();

            if (youngster is null || Loans.Host(youngster, owner, ai, season.UserTeamId) is not { } host)
                continue;

            Loans.Lend(youngster, owner, host);
            db.Transfers.Add(Loans.Record(season, youngster, owner, host, TransferWindow.Summer));
            moved.Add(youngster.Id);
            lentAlready.Add(owner.Id);
            ElevenPicker.PickBest(host);
            ElevenPicker.PickBest(owner);
        }
    }

    /// <summary>Completes a move between two computer clubs.</summary>
    private void Move(
        Season season, Player player, Team seller, Team buyer, decimal fee, TransferWindow window)
    {
        seller.Budget += fee;
        buyer.Budget -= fee;
        seller.Ledger.Sales += fee;
        buyer.Ledger.Purchases += fee;

        seller.Players.Remove(player);
        buyer.Players.Add(player);

        player.TeamId = buyer.Id;
        player.LeaveLineup();
        Contracts.Sign(player, buyer.LeagueKey);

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
            Amount = fee,
            Week = season.CurrentWeek,
            Year = season.Year,
            Window = window,
            CompletedAt = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Bids left unanswered when the window shuts lapse, so a manager does not
    /// come back in March to an inbox of offers nobody can act on.
    /// </summary>
    private async Task ExpireOpenOffersAsync(Season season, CancellationToken ct)
    {
        var open = await db.TransferOffers
            .Where(o => o.SeasonId == season.Id && o.Status == OfferStatus.Pending)
            .ToListAsync(ct);

        if (open.Count == 0)
            return;

        foreach (var offer in open)
        {
            offer.Status = OfferStatus.Expired;
            offer.ResponseReason = "Transfer pəncərəsi bağlandı.";
        }

        await db.SaveChangesAsync(ct);
    }
}
