using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Finances;
using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Careers;

public interface IClubOfficeService
{
    Task<ClubOfficeDto> GetAsync(string userId, Guid seasonId, CancellationToken ct = default);

    Task<ContractDto> RenewAsync(
        string userId, Guid seasonId, Guid playerId, int years, CancellationToken ct = default);

    /// <summary>Starts a new stand at the manager's club, paid from the budget now.</summary>
    Task<ClubOfficeDto> BuildStandAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>Sets one backroom post of the manager's club, 1 (ordinary) to 3 (excellent).</summary>
    Task<ClubOfficeDto> SetStaffAsync(string userId, Guid seasonId, StaffRole role, int level, CancellationToken ct = default);

    /// <summary>Signs a boy from the academy to the squad, or lets him go.</summary>
    Task<ClubOfficeDto> DecideProspectAsync(string userId, Guid seasonId, Guid prospectId, bool sign, CancellationToken ct = default);

    /// <summary>Signs one of this season's sponsor offers; open until the deadline week.</summary>
    Task<ClubOfficeDto> SignSponsorAsync(string userId, Guid seasonId, SponsorDeal deal, CancellationToken ct = default);

    /// <summary>Asks the board for transfer money; allowed once in each half of the season.</summary>
    Task<BudgetAnswerDto> AskForBudgetAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>Tells one of the manager's players he will play in the next match.</summary>
    Task<PlayerDto> PromiseAsync(string userId, Guid seasonId, Guid playerId, CancellationToken ct = default);

    /// <summary>The manager's club's records in this save; null fields where none is set yet.</summary>
    Task<ClubRecordsDto> RecordsAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>The press conference after the manager's latest match, if he has not yet faced it.</summary>
    Task<PressConferenceDto> PressAsync(string userId, Guid seasonId, CancellationToken ct = default);

    /// <summary>Gives the press his answer about his latest match; once for each match.</summary>
    Task<PressResultDto> AnswerPressAsync(
        string userId, Guid seasonId, PressAnswer answer, CancellationToken ct = default);
}

/// <summary>
/// The manager's office: what the club earns and pays, what the board wants,
/// and the contracts he has to deal with before players walk away.
/// </summary>
public class ClubOfficeService(IAppDbContext db, IStandingsCalculator standings) : IClubOfficeService
{
    /// <summary>A player who has just been offered a new deal feels wanted.</summary>
    public const int RenewalMoraleLift = 5;

    public async Task<ClubOfficeDto> GetAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        if (season.UserTeamId is not { } teamId)
            return new ClubOfficeDto(null, null, null,
                new BoardDto(BoardGoal.None, 0, season.BoardConfidence, null, 0, season.SackedBy), []);

        var club = await db.Teams
            .AsNoTracking()
            .Include(t => t.Players)
            .FirstAsync(t => t.Id == teamId, ct);

        var wageBill = Wages.WageBill(club.Players);
        var weekly = Gate.Weekly(club.WeeklyIncome);
        var gates = await db.Matches
            .AsNoTracking()
            .Where(m => m.Competition.SeasonId == seasonId && m.HomeTeamId == teamId && m.GateReceipts != null)
            .OrderByDescending(m => m.WeekNumber).ThenByDescending(m => m.Day)
            .Select(m => new { Receipts = m.GateReceipts!.Value, Opponent = m.AwayTeam.Name })
            .ToListAsync(ct);
        var seasonWeeks = await SeasonWeeksAsync(seasonId, ct);
        var (rank, leagueSize) = await RankAsync(seasonId, teamId, ct);
        var finances = new ClubFinancesDto(
            club.Budget, weekly, wageBill, weekly - wageBill - ClubStaff.WeeklyBill(club),
            gates.Sum(g => g.Receipts), gates.Count,
            gates.FirstOrDefault()?.Receipts, gates.FirstOrDefault()?.Opponent,
            StadiumOf(club, seasonWeeks),
            LedgerOf(club.Ledger),
            club.LastLedger.TotalIn == 0 && club.LastLedger.TotalOut == 0 ? null : LedgerOf(club.LastLedger),
            StaffOf(club, Math.Min(season.CurrentWeek, seasonWeeks)),
            ClubStaff.WeeklyBill(club),
            SponsorOf(club, season.CurrentWeek, leagueSize),
            BudgetHistory.Of(season, club.Id).Select(p => new BudgetPointDto(p.Week, p.Budget)).ToList());
        var board = new BoardDto(
            season.BoardGoal, season.BoardTargetRank, season.BoardConfidence, rank, leagueSize, season.SackedBy,
            season.GameMode == GameMode.ManagerMode
                ? BoardBudget.WhyNot(season, seasonWeeks)
                : "İdarə heyəti yalnız menecer rejimində var.");

        // The club's own players: those away on loan are still under contract
        // here and come home to it at the summer; those borrowed are not.
        var away = await db.Players.Where(p => p.LoanedFromTeamId == club.Id).ToListAsync(ct);
        var contracts = club.Players
            .Where(p => !p.IsOnLoan)
            .Concat(away)
            .OrderBy(p => p.ContractYears)
            .ThenByDescending(p => p.Overall)
            .Select(p => ToDto(p, club.LeagueKey))
            .ToList();

        var academy = AcademyIntake.Read(season)
            .Select(b => new ProspectDto(b.Id, b.Name, b.Position, b.Role, b.Age, b.Nationality, b.Overall,
                AcademyIntake.Wage(club, b), b.Pace, b.Shooting, b.Passing, b.Dribbling, b.Defending, b.Physical))
            .ToList();

        return new ClubOfficeDto(club.Id, club.Name, finances, board, contracts, academy);
    }

    public async Task<ContractDto> RenewAsync(
        string userId, Guid seasonId, Guid playerId, int years, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Müqaviləni yalnız idarə etdiyiniz klubun oyunçusu ilə yeniləmək olar.");

        // His contract is with the club that owns him: a player away on loan
        // can be renewed, a borrowed one only by his own club.
        var player = await db.Players
            .FirstOrDefaultAsync(p => p.Id == playerId
                                      && ((p.TeamId == teamId && p.LoanedFromTeamId == null)
                                          || p.LoanedFromTeamId == teamId), ct)
            ?? throw new KeyNotFoundException("Bu oyunçu sizin klubunuzda deyil.");
        var owner = await db.Teams.FirstAsync(t => t.Id == teamId, ct);

        var max = Contracts.MaxYears(player.Age);
        if (years < 1 || years > max)
            throw new InvalidOperationException(max == 1
                ? $"{player.Name} yalnız 1 illik müqavilə imzalayır."
                : $"Müqavilə 1 ildən {max} ilədək ola bilər.");

        if (!Contracts.WillTalk(player))
            throw new InvalidOperationException(player.HasRequestedTransfer
                ? $"{player.Name} klubdan getmək istəyir və yeni müqavilə imzalamır."
                : $"{player.Name} klubdan narazıdır və yeni müqavilə istəmir.");

        // The season being played still counts, so the new deal runs that many
        // seasons beyond it.
        var length = years + 1;
        if (length <= player.ContractYears)
            throw new InvalidOperationException("Yeni müqavilə indikindən qısa ola bilməz.");

        player.Wage = Contracts.Demand(player, owner.LeagueKey);
        player.ContractYears = length;
        player.Morale = Math.Min(100, player.Morale + RenewalMoraleLift);

        await db.SaveChangesAsync(ct);

        return ToDto(player, owner.LeagueKey);
    }

    private static ContractDto ToDto(Player player, string country) => new(
        player.Id,
        player.Name,
        player.Position,
        player.Age,
        player.Overall,
        player.Morale,
        player.Wage,
        player.ContractYears,
        Contracts.Demand(player, country),
        Contracts.WillTalk(player),
        Contracts.MaxYears(player.Age),
        player.HasRequestedTransfer);

    private async Task<(int? Rank, int Size)> RankAsync(Guid seasonId, Guid teamId, CancellationToken ct)
    {
        var league = await db.Competitions
            .AsNoTracking()
            .Include(c => c.Entries)
            .FirstOrDefaultAsync(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.League
                                      && c.Entries.Any(e => e.TeamId == teamId), ct);
        if (league is null)
            return (null, 0);

        var played = await db.Matches
            .AsNoTracking()
            .Where(m => m.CompetitionId == league.Id && m.IsPlayed)
            .ToListAsync(ct);
        if (played.Count == 0)
            return (null, league.TeamCount);

        var ids = league.Entries.Select(e => e.TeamId).ToList();
        var clubs = await db.Teams.AsNoTracking().Where(t => ids.Contains(t.Id)).ToListAsync(ct);

        return (standings.Calculate(clubs, played).First(r => r.TeamId == teamId).Rank, league.TeamCount);
    }

    public async Task<ClubOfficeDto> BuildStandAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Klubunuz yoxdur.");

        var club = await db.Teams.FirstAsync(t => t.Id == teamId, ct);
        var seasonWeeks = await SeasonWeeksAsync(seasonId, ct);
        var cost = Stadium.Cost(club.WeeklyIncome, seasonWeeks, club.Stands);

        if (Stadium.WhyNot(club.Stands, club.StandWeeksLeft, club.Budget, cost) is { } reason)
            throw new InvalidOperationException(reason);

        Stadium.Start(club, seasonWeeks);
        await db.SaveChangesAsync(ct);

        return await GetAsync(userId, seasonId, ct);
    }

    public async Task<ClubOfficeDto> SetStaffAsync(
        string userId, Guid seasonId, StaffRole role, int level, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Klubunuz yoxdur.");
        if (level is < ClubStaff.Ordinary or > ClubStaff.Excellent)
            throw new InvalidOperationException("Heyətin səviyyəsi 1 ilə 3 arasında olmalıdır.");

        var club = await db.Teams.FirstAsync(t => t.Id == teamId, ct);
        var current = ClubStaff.LevelOf(club, role);

        // A dearer hire needs money in the bank; letting someone go never does.
        if (ClubStaff.WeeklyCost(club, level) > ClubStaff.WeeklyCost(club, current) && club.Budget < 0)
            throw new InvalidOperationException("Büdcə mənfi olanda daha bahalı heyət tutmaq olmaz.");

        var weeksGone = Math.Min(season.CurrentWeek, await SeasonWeeksAsync(seasonId, ct));
        var backPay = ClubStaff.BackPay(club, role, current, level, weeksGone);
        if (backPay > 0 && backPay > club.Budget)
            throw new InvalidOperationException(
                $"Gənclər məşqçisi ilin keçən {weeksGone} həftəsi üçün də haqq istəyir: €{backPay:N0}. Büdcə çatmır.");

        ClubStaff.Set(club, role, level);
        club.Budget -= backPay;
        club.Ledger.Staff += backPay;
        await db.SaveChangesAsync(ct);

        return await GetAsync(userId, seasonId, ct);
    }

    public async Task<ClubOfficeDto> DecideProspectAsync(
        string userId, Guid seasonId, Guid prospectId, bool sign, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Klubunuz yoxdur.");

        var prospects = AcademyIntake.Read(season);
        var boy = prospects.FirstOrDefault(p => p.Id == prospectId)
            ?? throw new KeyNotFoundException("Bu gənc artıq akademiyada deyil.");

        if (sign)
        {
            var club = await db.Teams.Include(t => t.Players).FirstAsync(t => t.Id == teamId, ct);
            if (club.Players.Count >= SquadLimits.MaximumSquad)
                throw new InvalidOperationException(
                    $"Heyət doludur: ən çoxu {SquadLimits.MaximumSquad} oyunçu ola bilər.");

            // Through the set as well as the squad: the id is set up front.
            var player = AcademyIntake.Sign(club, boy);
            club.Players.Add(player);
            db.Players.Add(player);
        }

        AcademyIntake.Write(season, prospects.Where(p => p.Id != prospectId));
        await db.SaveChangesAsync(ct);

        return await GetAsync(userId, seasonId, ct);
    }

    public async Task<ClubOfficeDto> SignSponsorAsync(
        string userId, Guid seasonId, SponsorDeal deal, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Klubunuz yoxdur.");
        if (deal is not (SponsorDeal.Fixed or SponsorDeal.PerWin or SponsorDeal.Finish))
            throw new InvalidOperationException("Belə sponsor təklifi yoxdur.");

        var club = await db.Teams.FirstAsync(t => t.Id == teamId, ct);
        if (club.SponsorDeal != SponsorDeal.None)
            throw new InvalidOperationException("Bu mövsümün sponsor müqaviləsi artıq imzalanıb.");
        if (!Sponsorship.IsOpen(club, season.CurrentWeek))
            throw new InvalidOperationException(
                $"Sponsor təkliflərini yalnız mövsümün ilk {Sponsorship.Deadline} həftəsində seçmək olar.");

        Sponsorship.Sign(club, deal);
        await db.SaveChangesAsync(ct);

        return await GetAsync(userId, seasonId, ct);
    }

    public async Task<BudgetAnswerDto> AskForBudgetAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);
        if (season.GameMode != GameMode.ManagerMode)
            throw new InvalidOperationException("İdarə heyəti yalnız menecer rejimində var.");

        var seasonWeeks = await SeasonWeeksAsync(seasonId, ct);
        if (BoardBudget.WhyNot(season, seasonWeeks) is { } reason)
            throw new InvalidOperationException(reason);

        var club = await db.Teams.FirstAsync(t => t.Id == season.UserTeamId, ct);
        var answer = BoardBudget.Decide(season.BoardConfidence, club.Budget, club.WeeklyIncome);

        club.Budget += answer.Amount;
        club.Ledger.BoardGrants += answer.Amount;
        season.BoardConfidence = Board.Clamp(season.BoardConfidence + answer.ConfidenceChange);
        season.BudgetAskedHalf = BoardBudget.HalfOf(season.Year, season.CurrentWeek, seasonWeeks);
        await db.SaveChangesAsync(ct);

        return new BudgetAnswerDto(
            answer.Granted, answer.Amount, answer.ConfidenceChange, answer.Message,
            await GetAsync(userId, seasonId, ct));
    }

    public async Task<PlayerDto> PromiseAsync(
        string userId, Guid seasonId, Guid playerId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Klubunuz yoxdur.");

        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == playerId && p.TeamId == teamId, ct)
                     ?? throw new KeyNotFoundException("Bu oyunçu sizin klubunuzda deyil.");

        if (Promises.WhyNot(player) is { } reason)
            throw new InvalidOperationException(reason);

        Promises.Make(player);
        await db.SaveChangesAsync(ct);

        return player.ToDto();
    }

    private static StadiumDto StadiumOf(Team club, int seasonWeeks)
    {
        var atMost = club.Stands >= Stadium.MaxStands;
        var cost = Stadium.Cost(club.WeeklyIncome, seasonWeeks, club.Stands);

        return new StadiumDto(
            club.Stands,
            Stadium.MaxStands,
            (int)Math.Round((Stadium.Capacity(club.Stands) - 1m) * 100m),
            club.StandWeeksLeft,
            atMost ? null : cost,
            Stadium.SeasonGain(club.WeeklyIncome, seasonWeeks),
            Stadium.WhyNot(club.Stands, club.StandWeeksLeft, club.Budget, cost));
    }

    public async Task<ClubRecordsDto> RecordsAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);
        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Klubunuz yoxdur.");

        var records = await db.Teams.AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => t.Records)
            .FirstAsync(ct);

        // This season, read live and set against the closed seasons' records.
        var played = await ClubRecordBook.PlayedAsync(db, seasonId, teamId, ct);
        var (win, defeat) = ClubRecordBook.Extremes(teamId, played, season.Year);
        var scorers = await ClubRecordBook.TopScorersAsync(db, seasonId, teamId, season.Year, ct);

        var bestWin = ClubRecordBook.BetterWin(ClubRecordBook.Win(records), win);
        var worstDefeat = ClubRecordBook.WorseDefeat(ClubRecordBook.Defeat(records), defeat);
        var scorer = ClubRecordBook.BetterScorer(ClubRecordBook.TopScorer(records), scorers.GetValueOrDefault(teamId));

        var signing = await db.Transfers.AsNoTracking()
            .Where(t => t.SeasonId == seasonId && t.ToTeamId == teamId && !t.IsLoan && t.Amount > 0)
            .OrderByDescending(t => t.Amount).ThenBy(t => t.Year)
            .Select(t => new TransferRecordDto(t.PlayerName, t.FromTeamName, t.Amount, t.Year))
            .FirstOrDefaultAsync(ct);
        var sale = await db.Transfers.AsNoTracking()
            .Where(t => t.SeasonId == seasonId && t.FromTeamId == teamId && !t.IsLoan && t.Amount > 0)
            .OrderByDescending(t => t.Amount).ThenBy(t => t.Year)
            .Select(t => new TransferRecordDto(t.PlayerName, t.ToTeamName, t.Amount, t.Year))
            .FirstOrDefaultAsync(ct);

        static MatchRecordDto? Of(ClubRecordBook.Score? s) =>
            s is null ? null : new MatchRecordDto(s.For, s.Against, s.Opponent, s.Year);

        return new ClubRecordsDto(
            Of(bestWin), Of(worstDefeat),
            scorer is null ? null : new ScorerRecordDto(scorer.Name, scorer.Goals, scorer.Year),
            signing, sale);
    }

    private static LedgerDto LedgerOf(ClubLedger l) => new(
        l.Income, l.Gate, l.Prizes, l.Sales, l.BoardGrants, l.Sponsor,
        l.Wages, l.Purchases, l.Building, l.Scouting, l.Staff,
        l.TotalIn, l.TotalOut, l.Balance);

    private static SponsorDto SponsorOf(Team club, int seasonWeek, int leagueSize) => new(
        club.SponsorDeal,
        Sponsorship.Title(club.SponsorDeal),
        Sponsorship.IsOpen(club, seasonWeek),
        Sponsorship.Deadline,
        club.Ledger.Sponsor,
        new[] { SponsorDeal.Fixed, SponsorDeal.PerWin, SponsorDeal.Finish }
            .Select(deal => new SponsorOfferDto(
                deal, Sponsorship.Title(deal), Sponsorship.SigningFee(club, deal),
                Sponsorship.Describe(club, deal, leagueSize)))
            .ToList());

    private static List<StaffPostDto> StaffOf(Team club, int weeksGone) => ClubStaff.Roles
        .Select(role => new StaffPostDto(
            role,
            ClubStaff.Title(role),
            ClubStaff.LevelOf(club, role),
            Enumerable.Range(ClubStaff.Ordinary, ClubStaff.Excellent)
                .Select(level => new StaffLevelDto(
                    level, ClubStaff.LevelName(level), ClubStaff.WeeklyCost(club, level), ClubStaff.Effect(role, level),
                    ClubStaff.BackPay(club, role, ClubStaff.LevelOf(club, role), level, weeksGone)))
                .ToList()))
        .ToList();

    /// <summary>The season's length in weeks, as the gate is priced against it.</summary>
    private Task<int> SeasonWeeksAsync(Guid seasonId, CancellationToken ct) =>
        Europe.SeasonCalendar.LengthAsync(db, seasonId, ct);

    public async Task<PressConferenceDto> PressAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: false, ct);
        if (season.UserTeamId is not { } teamId)
            return NoPress("Klubunuz yoxdur.");

        var match = await LatestMatchAsync(seasonId, teamId, ct);
        if (match is null)
            return NoPress("Klubunuz bu mövsüm hələ oynamayıb.");
        if (season.PressMatchId == match.Id)
            return NoPress("Son matç haqqında artıq danışmısınız. Növbəti matçdan sonra jurnalistlər yenə gələcək.");

        var (goalsFor, goalsAgainst) = Score(match, teamId);
        var outcome = PressConference.OutcomeOf(goalsFor, goalsAgainst);
        var margin = Math.Max(0, goalsAgainst - goalsFor);
        var atHome = match.HomeTeamId == teamId;

        return new PressConferenceDto(
            true, null, match.Id,
            atHome ? match.AwayTeam.Name : match.HomeTeam.Name,
            atHome, goalsFor, goalsAgainst, match.Competition.Name,
            PressConference.Options(outcome)
                .Select(a => new PressOptionDto(a, PressConference.Label(a), PressConference.Hint(a, outcome, margin)))
                .ToList());
    }

    public async Task<PressResultDto> AnswerPressAsync(
        string userId, Guid seasonId, PressAnswer answer, CancellationToken ct = default)
    {
        var season = await OwnedSeasonAsync(userId, seasonId, tracked: true, ct);
        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Klubunuz yoxdur.");

        var match = await LatestMatchAsync(seasonId, teamId, ct)
                    ?? throw new InvalidOperationException("Klubunuz bu mövsüm hələ oynamayıb.");
        if (season.PressMatchId == match.Id)
            throw new InvalidOperationException("Son matç haqqında artıq danışmısınız.");

        var (goalsFor, goalsAgainst) = Score(match, teamId);
        var effect = PressConference.Answer(
            answer,
            PressConference.OutcomeOf(goalsFor, goalsAgainst),
            Math.Max(0, goalsAgainst - goalsFor),
            PressConference.PlayedFor(MatchStatisticsStore.Read(match.StatisticsJson), teamId));

        var ids = effect.Morale.Keys.ToList();
        var players = await db.Players.Where(p => ids.Contains(p.Id) && p.TeamId == teamId).ToListAsync(ct);
        foreach (var player in players)
            player.Morale = Math.Clamp(player.Morale + effect.Morale[player.Id], 0, 100);

        // Only a manager has a board to answer to.
        var confidence = season.GameMode == GameMode.ManagerMode ? effect.Confidence : 0;
        season.BoardConfidence = Board.Clamp(season.BoardConfidence + confidence);
        season.PressMatchId = match.Id;
        await db.SaveChangesAsync(ct);

        return new PressResultDto(
            effect.Message,
            players.Count(p => effect.Morale[p.Id] > 0),
            players.Count(p => effect.Morale[p.Id] < 0),
            confidence);
    }

    private static PressConferenceDto NoPress(string reason) =>
        new(false, reason, null, null, null, null, null, null, []);

    private static (int For, int Against) Score(Match match, Guid teamId) =>
        match.HomeTeamId == teamId ? (match.HomeGoals, match.AwayGoals) : (match.AwayGoals, match.HomeGoals);

    /// <summary>The manager's club's latest match played this season.</summary>
    private Task<Match?> LatestMatchAsync(Guid seasonId, Guid teamId, CancellationToken ct) =>
        db.Matches
            .AsNoTracking()
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Include(m => m.Competition)
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed
                        && (m.HomeTeamId == teamId || m.AwayTeamId == teamId))
            .OrderByDescending(m => m.WeekNumber).ThenByDescending(m => m.Day)
            .FirstOrDefaultAsync(ct);

    private async Task<Season> OwnedSeasonAsync(string userId, Guid seasonId, bool tracked, CancellationToken ct)
    {
        var query = tracked ? db.Seasons : db.Seasons.AsNoTracking();

        return await query.FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct)
               ?? throw new KeyNotFoundException("Mövsüm tapılmadı.");
    }
}
