using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Careers;
using TactIQ.Application.Finances;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.News;

/// <summary>
/// Writes the manager's news feed.
///
/// It looks at what a week left behind (the events of its matches, the deals
/// the market made, the board's mood before and after) rather than being told
/// by each system as it goes, so the match engine, the market and the board
/// know nothing about news and can change without it.
/// </summary>
public class Newsroom(IAppDbContext db, IStandingsCalculator standings)
{
    /// <summary>The most items a save keeps; older ones are dropped.</summary>
    public const int MaxItemsPerSave = 300;

    /// <summary>A deal between two other clubs is news from this fee up.</summary>
    public const decimal BigTransferFee = 40_000_000m;

    /// <summary>Confidence below which the board says it is worried.</summary>
    public const int BoardWorried = 40;

    /// <summary>Confidence below which the board gives its last warning.</summary>
    public const int BoardLastWarning = 20;

    /// <summary>Confidence from which the board says it is pleased.</summary>
    public const int BoardPleased = 75;

    /// <summary>
    /// Where the manager stood before the week was judged, and which of his
    /// players had already asked to leave.
    /// </summary>
    public record Before(
        Guid? ClubId, int Confidence, string? SackedBy, IReadOnlySet<Guid> Requests, int StandWeeksLeft = 0);

    public static Before Take(Season season, IReadOnlySet<Guid>? requests = null, int standWeeksLeft = 0) =>
        new(season.UserTeamId, season.BoardConfidence, season.SackedBy, requests ?? new HashSet<Guid>(), standWeeksLeft);

    /// <summary>Weeks left on the stand the manager's club is building, for <see cref="Take"/>.</summary>
    public static async Task<int> StandWeeksLeftAsync(IAppDbContext db, Guid? clubId, CancellationToken ct) =>
        clubId is { } club
            ? await db.Teams.Where(t => t.Id == club).Select(t => t.StandWeeksLeft).FirstOrDefaultAsync(ct)
            : 0;

    /// <summary>The players at the manager's club who have asked to leave, for <see cref="Take"/>.</summary>
    public static async Task<IReadOnlySet<Guid>> RequestsAtAsync(IAppDbContext db, Guid? clubId, CancellationToken ct) =>
        clubId is { } club
            ? (await db.Players
                .Where(p => p.TeamId == club && p.TransferRequestClubId == club)
                .Select(p => p.Id)
                .ToListAsync(ct)).ToHashSet()
            : new HashSet<Guid>();

    /// <summary>
    /// The news of the week the season has just moved on to. Call it once the
    /// week's matches are saved, the board has judged and the market has run.
    /// </summary>
    public async Task WriteWeekAsync(Season season, int totalWeeks, Before before, CancellationToken ct = default)
    {
        var week = season.CurrentWeek;
        var items = new List<NewsItem>();
        var stamp = DateTime.UtcNow;
        void Add(NewsKind kind, string headline, string? body, Guid? teamId) =>
            items.Add(New(season, week, kind, headline, body, teamId, stamp.AddMilliseconds(items.Count)));

        var clubId = before.ClubId;

        if (clubId is { } club)
        {
            await WriteSquadNewsAsync(season, week, club, Add, ct);
            await WriteTransferRequestsAsync(club, before.Requests, Add, ct);
            await WriteStadiumAsync(club, before.StandWeeksLeft, Add, ct);
            await WriteBrokenPromisesAsync(club, week, Add, ct);
            await WriteOffersAsync(season, week, club, Add, ct);
            await WriteScoutReportsAsync(season, week, club, Add, ct);
        }

        await WriteTransfersAsync(season, week, clubId, Add, ct);
        await WriteWindowAsync(season, week, totalWeeks, clubId, Add, ct);

        if (season.GameMode == GameMode.ManagerMode && clubId is { } managed)
        {
            WriteBoard(season, before, managed, Add);
            if (season.SackedBy is not null && before.SackedBy is null)
                await WriteJobOffersAsync(season, Add, ct);
        }

        await WriteTrophiesAsync(season, week, clubId, Add, ct);

        if (clubId is { } own)
        {
            await WriteTeamOfTheWeekAsync(season, week, own, Add, ct);
            await WriteMidSeasonAsync(season, week, own, Add, ct);
            await WritePlayerOfTheMonthAsync(season, week, own, Add, ct);
            await WriteMomentsAsync(season, week, own, Add, ct);
        }

        await WriteAchievementsAsync(season, clubId, promotedNow: false, Add, ct);

        await SaveAsync(season.Id, items, ct);
    }

    /// <summary>
    /// The summer's news: what the board made of the year, and who left the
    /// club. Written with the new year's number, at week 0.
    /// </summary>
    /// <summary>"Arsenal, orta reytinq 7.62." — and a word of pride when it is one of ours.</summary>
    private static string Award(string? team, double? rating, string? clubName)
    {
        var line = $"{team}, orta reytinq {rating?.ToString("0.00", CultureInfo.InvariantCulture)}.";
        return team is not null && team == clubName ? $"{line} Sizin oyunçunuzdur." : line;
    }

    public async Task WriteSummerAsync(
        Season season,
        Guid? clubId,
        string? clubName,
        SeasonRollover.BoardVerdict? verdict,
        IReadOnlyList<SeasonRollover.ReleasedPlayer> released,
        IReadOnlyList<SeasonRollover.RetiredPlayer> retired,
        CancellationToken ct = default,
        IReadOnlyList<SeasonRollover.ReturnedPlayer>? returned = null,
        SeasonRecord? league = null,
        IReadOnlyList<Promotion.Move>? moves = null,
        IReadOnlyList<SeasonRollover.DevelopedPlayer>? improved = null)
    {
        var items = new List<NewsItem>();
        var stamp = DateTime.UtcNow;
        void Add(NewsKind kind, string headline, string? body, Guid? teamId) =>
            items.Add(New(season, 0, kind, headline, body, teamId, stamp.AddMilliseconds(items.Count)));

        if (verdict is not null)
        {
            var finished = verdict.FinishedRank is { } rank ? $"{rank}. yerdə bitirdiniz" : "Mövsüm bitdi";
            var target = $"hədəf {verdict.TargetRank}. yer idi";

            if (verdict.Dismissed)
            {
                Add(NewsKind.Dismissed, $"{verdict.ClubName} sizi işdən çıxardı",
                    $"{finished}, {target}. İş təklif edən klublardan birini seçə bilərsiniz.", clubId);
            }
            else
            {
                Add(NewsKind.SeasonReview,
                    verdict.Met ? "İdarə heyəti mövsümdən razıdır" : "İdarə heyəti mövsümdən narazıdır",
                    $"{finished}, {target}. Etimad: {verdict.Confidence}/100.", clubId);

                if (verdict.NextGoal != BoardGoal.None)
                    Add(NewsKind.Board, "Yeni mövsümün hədəfi",
                        $"{GoalText(verdict.NextGoal)} ({verdict.NextTargetRank}. yer və ya yuxarı).", clubId);
            }
        }

        if (verdict is not null)
            await WriteJobOffersAsync(season, Add, ct);

        foreach (var move in (moves ?? []).Where(m => m.TeamId == clubId))
            Add(NewsKind.Promotion,
                move.Up ? $"{move.TeamName} {move.To}-ə yüksəldi!" : $"{move.TeamName} {move.From}-dən düşdü",
                move.Up
                    ? $"Yeni mövsümü {move.To}-də başlayırsınız."
                    : $"Yeni mövsüm {move.To}-də olacaq.", clubId);

        foreach (var country in (moves ?? []).GroupBy(m => m.Country))
        {
            var up = country.Where(m => m.Up).ToList();
            var down = country.Where(m => !m.Up).ToList();
            if (up.Count == 0)
                continue;

            Add(NewsKind.Promotion, $"{up[0].To}: yüksələnlər və düşənlər",
                $"Yüksələnlər: {string.Join(", ", up.Select(m => m.TeamName))}. " +
                $"Düşənlər: {string.Join(", ", down.Select(m => m.TeamName))}.", null);
        }

        if (league?.TopScorerName is { } scorer)
            Add(NewsKind.Trophy, $"{league.CompetitionName}: mövsümün bombardiri {scorer}",
                $"{league.TopScorerTeamName}, {league.TopScorerGoals} qol.", clubId);

        if (league?.PlayerOfSeasonName is { } best)
            Add(NewsKind.Trophy, $"{league.CompetitionName}: mövsümün oyunçusu {best}",
                Award(league.PlayerOfSeasonTeamName, league.PlayerOfSeasonRating, clubName), clubId);

        if (league?.YoungPlayerName is { } young)
            Add(NewsKind.Trophy, $"{league.CompetitionName}: mövsümün ən yaxşı gənci {young}",
                Award(league.YoungPlayerTeamName, league.YoungPlayerRating, clubName), clubId);

        if (TeamOfSeason.Read(league?.TeamOfSeasonJson) is { Count: > 0 } eleven)
        {
            var ours = eleven.Where(p => p.TeamName == clubName).Select(p => p.Name).ToList();
            Add(NewsKind.Trophy, $"{league!.CompetitionName}: mövsümün 11-i",
                string.Join(", ", eleven.Select(p => $"{p.Name} ({p.TeamName})")) + "." +
                (ours.Count > 0 ? $" Sizin oyunçularınız: {string.Join(", ", ours)}." : ""),
                clubId);
        }

        foreach (var player in released)
            Add(NewsKind.Departure, $"{player.Name} klubdan getdi",
                player.ToTeamName is { } to
                    ? $"Müqaviləsi bitdi, {to} klubuna pulsuz keçdi."
                    : "Müqaviləsi bitdi.", clubId);

        foreach (var player in returned ?? [])
            Add(NewsKind.Loan,
                player.BackToUs ? $"{player.Name} icarədən qayıtdı" : $"{player.Name} klubuna qayıtdı",
                player.BackToUs
                    ? $"{player.OtherClub} klubunda {player.Appearances} matç oynadı."
                    : $"İcarə bitdi, {player.OtherClub} klubuna döndü. Sizdə {player.Appearances} matç oynadı.",
                clubId);

        if (clubName is not null)
        {
            foreach (var player in retired.Where(r => r.TeamName == clubName))
                Add(NewsKind.Departure, $"{player.Name} futbolu bitirdi",
                    player.ReplacedBy is { } youth
                        ? $"{player.Age} yaşında. Akademiyadan {youth} heyətə qalxdı."
                        : $"{player.Age} yaşında.", clubId);

            if (Risers(improved, clubName) is { Count: > 0 } risers)
                Add(NewsKind.Development, risers.Count == 1
                        ? $"{risers[0].Name} yay ərzində irəlilədi"
                        : "Gənclər yay ərzində irəlilədi",
                    string.Join(", ", risers.Select(p => $"{p.Name} ({p.Age}): {p.Before} → {p.After}")) + ".",
                    clubId);
        }

        // The academy's boys, drawn at the rollover just run.
        var academy = AcademyIntake.Read(season);
        if (academy.Count > 0 && clubId is not null)
            Add(NewsKind.Academy,
                academy.Count == 1 ? "Akademiyadan bir gənc gəldi" : $"Akademiyadan {academy.Count} gənc gəldi",
                string.Join(", ", academy.Select(b => $"{b.Name} ({b.Age}, {b.Position}, {b.Overall})"))
                    + ". Klub səhifəsində heyətə götürün və ya buraxın; növbəti yaya qədər gözləyirlər.",
                clubId);

        // The year's trophies are in its records now, and a promotion is in the moves.
        await WriteAchievementsAsync(season, clubId,
            promotedNow: (moves ?? []).Any(m => m.TeamId == clubId && m.Up), Add, ct);

        await SaveAsync(season.Id, items, ct);
    }

    /// <summary>Each milestone of the manager's career, the week he passes it.</summary>
    private async Task WriteAchievementsAsync(
        Season season, Guid? clubId, bool promotedNow, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        foreach (var earned in await Achievements.AwardAsync(db, season, promotedNow, ct))
            add(NewsKind.Achievement,
                $"Yeni nailiyyət: {Achievements.Title(earned.Kind)}",
                Achievements.Description(earned.Kind), clubId);
    }

    /// <summary>Up to this age a summer's progress is a young player's news.</summary>
    public const int YoungRiserAge = 23;

    /// <summary>A summer's progress worth a line: two points or more.</summary>
    public const int RiserPoints = 2;

    /// <summary>The club's young players who came on most over the summer, at most four.</summary>
    public static IReadOnlyList<SeasonRollover.DevelopedPlayer> Risers(
        IReadOnlyList<SeasonRollover.DevelopedPlayer>? improved, string clubName) =>
        (improved ?? [])
            .Where(p => p.TeamName == clubName && p.Age <= YoungRiserAge && p.After - p.Before >= RiserPoints)
            .OrderByDescending(p => p.After - p.Before).ThenByDescending(p => p.After)
            .Take(4)
            .ToList();

    /// <summary>
    /// The best eleven of the round just played in the manager's league, by
    /// match rating, naming those of his own players who made it.
    /// </summary>
    private async Task WriteTeamOfTheWeekAsync(
        Season season, int week, Guid clubId, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        var league = await db.Competitions
            .Where(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.League
                        && db.CompetitionEntries.Any(e => e.CompetitionId == c.Id && e.TeamId == clubId))
            .Select(c => new { c.Id, c.Name })
            .FirstOrDefaultAsync(ct);
        if (league is null)
            return;

        var matches = await db.Matches
            .Where(m => m.CompetitionId == league.Id && m.WeekNumber == week && m.IsPlayed)
            .ToListAsync(ct);
        // A free week for the league, or a round not yet played in full.
        if (matches.Count == 0)
            return;

        var round = await db.Matches
            .Where(m => m.CompetitionId == league.Id && m.WeekNumber <= week)
            .Select(m => m.WeekNumber)
            .Distinct()
            .CountAsync(ct);

        var teamIds = matches.SelectMany(m => new[] { m.HomeTeamId, m.AwayTeamId }).ToList();
        var players = await db.Players
            .Where(p => teamIds.Contains(p.TeamId))
            .ToDictionaryAsync(p => p.Id, ct);

        var eleven = TeamOfTheWeek.Of(matches, players);
        if (eleven.Count == 0)
            return;

        var best = eleven.OrderByDescending(p => p.Rating).First();
        var bestClub = await db.Teams.Where(t => t.Id == best.TeamId).Select(t => t.Name).FirstOrDefaultAsync(ct);
        var ours = eleven.Where(p => p.TeamId == clubId).Select(p => p.Name).ToList();

        var body = $"{TeamOfTheWeek.Lineup(eleven)} Ən yüksək reytinq: {best.Name} ({bestClub}), " +
                   $"{best.Rating.ToString("0.0", CultureInfo.InvariantCulture)}.";
        if (ours.Count > 0)
            body += $" Sizin oyunçularınız: {string.Join(", ", ours)}.";

        add(NewsKind.TeamOfTheWeek, $"Həftənin komandası: {league.Name}, {round}. tur", body,
            ours.Count > 0 ? clubId : null);
    }

    /// <summary>
    /// How the manager did in the decisive moments of the week's matches, in one
    /// line; a shoot-out he won gets a word of its own.
    /// </summary>
    private async Task WriteMomentsAsync(
        Season season, int week, Guid clubId, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        var matches = await db.Matches
            .AsNoTracking()
            .Where(m => m.Competition.SeasonId == season.Id && m.WeekNumber == week && m.IsPlayed
                        && m.StatisticsJson != null && (m.HomeTeamId == clubId || m.AwayTeamId == clubId))
            .Select(m => new
            {
                Source = new Live.MomentSource(
                    m.Id, m.WeekNumber, m.Day, m.HomeTeamId, m.HomeTeam.Name, m.AwayTeam.Name, m.StatisticsJson),
                m.HomePenalties,
                m.AwayPenalties
            })
            .ToListAsync(ct);

        var record = Live.MomentRecord.Of(clubId, matches.Select(m => m.Source));
        if (record.Matches == 0)
            return;

        var parts = new List<string>();
        if (record.Taken > 0)
            parts.Add($"{record.Taken} zərbədən {record.Scored}-i qol oldu");
        if (record.Faced > 0)
            parts.Add($"rəqibin {record.Faced} penaltisindən {record.Saved}-i qapıdan kənarda qaldı");

        var headline = record.Taken > 0
            ? $"Menecer {record.Taken} həlledici andan {record.Scored}-ni qola çevirdi"
            : $"Menecer rəqibin {record.Faced} penaltisindən {record.Saved}-ni dayandırdı";
        var body = $"Bu həftə həlledici anlarda {string.Join(", ", parts)}.";

        var shootout = matches.FirstOrDefault(m => m.HomePenalties is not null && m.AwayPenalties is not null
            && record.ByMatch.Any(r => r.MatchId == m.Source.MatchId));
        if (shootout is not null)
        {
            var home = shootout.Source.HomeTeamId == clubId;
            var ours = home ? shootout.HomePenalties!.Value : shootout.AwayPenalties!.Value;
            var theirs = home ? shootout.AwayPenalties!.Value : shootout.HomePenalties!.Value;
            var opponent = home ? shootout.Source.AwayName : shootout.Source.HomeName;
            body += ours > theirs
                ? $" {opponent} ilə penalti seriyası {ours}–{theirs} qazanıldı."
                : $" {opponent} ilə penalti seriyası {ours}–{theirs} uduzuldu.";
        }

        add(NewsKind.DecisiveMoments, headline, body, clubId);
    }

    /// <summary>The club's first half, the week its league plays the round that halves it.</summary>
    private async Task WriteMidSeasonAsync(
        Season season, int week, Guid clubId, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        var league = await db.Competitions
            .Where(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.League
                        && db.CompetitionEntries.Any(e => e.CompetitionId == c.Id && e.TeamId == clubId))
            .FirstOrDefaultAsync(ct);
        if (league is null)
            return;

        var matches = await db.Matches.Where(m => m.CompetitionId == league.Id).ToListAsync(ct);
        var half = MidSeason.HalfRound(league.TotalWeeks);
        var weeks = matches.Select(m => m.WeekNumber).Distinct().Count();
        if (half < 1 || weeks < half || LeagueCalendar.WeekOfRound(matches.Select(m => m.WeekNumber).ToList(), half) != week)
            return;
        // Written once the half is in full, not while a match of it waits.
        if (matches.Any(m => m.WeekNumber <= week && !m.IsPlayed))
            return;

        var teamIds = await db.CompetitionEntries
            .Where(e => e.CompetitionId == league.Id)
            .Select(e => e.TeamId)
            .ToListAsync(ct);
        var teams = await db.Teams.Where(t => teamIds.Contains(t.Id)).ToListAsync(ct);
        var table = standings.Calculate(teams, matches.Where(m => m.IsPlayed));
        if (table.FirstOrDefault(r => r.TeamId == clubId) is not { } row)
            return;

        var club = await db.Teams.Include(t => t.Players).FirstAsync(t => t.Id == clubId, ct);
        var clubMatches = await db.Matches
            .AsNoTracking()
            .Where(m => m.Competition.SeasonId == season.Id && m.IsPlayed && m.StatisticsJson != null
                        && (m.HomeTeamId == clubId || m.AwayTeamId == clubId))
            .ToListAsync(ct);
        var lines = PlayerHistory.Lines(season, clubMatches, [club]).Where(l => l.TeamId == clubId).ToList();
        var (player, scorer) = YearReview.Stars(lines, club.Players.ToDictionary(p => p.Id, p => p.Name), clubMatches.Count);

        var target = season.GameMode == GameMode.ManagerMode ? season.BoardTargetRank : 0;
        var (headline, body) = MidSeason.Write(league.Name, row, table[0], table.Count, target, player, scorer);
        add(NewsKind.MidSeason, headline, body, clubId);
    }

    /// <summary>
    /// The best player of the manager's league over the month just ended.
    /// One of his own is told so, and is the happier for it.
    /// </summary>
    private async Task WritePlayerOfTheMonthAsync(
        Season season, int week, Guid clubId, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        if (!PlayerOfTheMonth.IsAwardWeek(week))
            return;

        var league = await db.Competitions
            .Where(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.League
                        && db.CompetitionEntries.Any(e => e.CompetitionId == c.Id && e.TeamId == clubId))
            .Select(c => new { c.Id, c.Name })
            .FirstOrDefaultAsync(ct);
        if (league is null)
            return;

        var from = week - PlayerOfTheMonth.WeeksPerMonth + 1;
        var matches = await db.Matches
            .AsNoTracking()
            .Where(m => m.CompetitionId == league.Id && m.IsPlayed && m.StatisticsJson != null
                        && m.WeekNumber >= from && m.WeekNumber <= week)
            .ToListAsync(ct);
        if (PlayerOfTheMonth.Pick(matches) is not { } winner)
            return;

        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == winner.PlayerId, ct);
        if (player is null)
            return;
        var club = await db.Teams.Where(t => t.Id == winner.TeamId).Select(t => t.Name).FirstOrDefaultAsync(ct);
        var ours = player.TeamId == clubId;

        var body = $"{player.Name} ({club}): {winner.Appearances} matçda orta reytinq " +
                   $"{winner.AverageRating.ToString("0.00", CultureInfo.InvariantCulture)}, " +
                   $"{winner.Goals} qol, {winner.Assists} ötürmə.";
        if (ours)
        {
            player.Morale = PlayerSpirit.ClampMorale(player.Morale + PlayerOfTheMonth.MoraleLift);
            body += " Sizin oyunçunuzdur; əhvalı yüksəldi.";
        }

        add(NewsKind.PlayerOfTheMonth,
            $"Ayın oyunçusu: {league.Name}, {PlayerOfTheMonth.MonthOf(week)}. ay", body, ours ? clubId : null);
    }

    private async Task WriteSquadNewsAsync(
        Season season, int week, Guid clubId, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        // His matches first, a handful, so the events are read by match and
        // not searched for across the whole season's.
        var matchIds = await db.Matches
            .Where(m => m.Competition.SeasonId == season.Id
                        && m.WeekNumber == week
                        && m.IsPlayed
                        && (m.HomeTeamId == clubId || m.AwayTeamId == clubId))
            .Select(m => m.Id)
            .ToListAsync(ct);

        if (matchIds.Count == 0)
            return;

        var events = await db.MatchEvents
            .Where(e => matchIds.Contains(e.MatchId)
                        && e.TeamId == clubId
                        && e.PlayerId != null
                        && (e.EventType == MatchEventType.Injury || e.EventType == MatchEventType.RedCard))
            .Select(e => new { e.EventType, PlayerId = e.PlayerId!.Value })
            .ToListAsync(ct);

        if (events.Count == 0)
            return;

        var ids = events.Select(e => e.PlayerId).Distinct().ToList();
        var players = await db.Players
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var e in events.DistinctBy(e => (e.EventType, e.PlayerId)))
        {
            if (!players.TryGetValue(e.PlayerId, out var player))
                continue;

            if (e.EventType == MatchEventType.Injury)
                add(NewsKind.Injury, $"{player.Name} zədələndi",
                    player.MatchesInjured > 0
                        ? $"{InjuryRules.Describe(player.Injury)}: {player.MatchesInjured} həftə oynaya bilməyəcək."
                        : "Zədə yüngüldür, növbəti matça hazırdır.", clubId);
            else
                add(NewsKind.Suspension, $"{player.Name} qırmızı vərəqə aldı",
                    player.MatchesSuspended > 0
                        ? $"{player.MatchesSuspended} matç cəzalıdır."
                        : null, clubId);
        }
    }

    /// <summary>
    /// A player who asked to leave this week, and one who has taken his
    /// request back. One who was sold is news of another kind.
    /// </summary>
    private async Task WriteTransferRequestsAsync(
        Guid clubId, IReadOnlySet<Guid> before, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        var asked = before.ToList();
        var squad = await db.Players
            .Where(p => p.TeamId == clubId && (p.TransferRequestClubId == clubId || asked.Contains(p.Id)))
            .Select(p => new { p.Id, p.Name, p.Morale, p.WeeksUnhappy, Asking = p.TransferRequestClubId == clubId })
            .ToListAsync(ct);

        foreach (var player in squad.OrderBy(p => p.Name))
        {
            if (player.Asking && !before.Contains(player.Id))
                add(NewsKind.TransferRequest, $"{player.Name} klubdan getmək istəyir",
                    $"Əhvalı {player.WeeksUnhappy} həftədir aşağıdır ({player.Morale}). "
                    + "Transfer pəncərəsi açıq olanda klublar ona hər həftə təklif göndərəcək, qiyməti də düşüb; "
                    + "müqaviləsini də yeniləmir. Onu oynatsanız və əhvalı "
                    + $"{TransferRequests.ContentMorale}-ə qalxsa, istəyini geri götürər.", clubId);
            else if (!player.Asking && before.Contains(player.Id))
                add(NewsKind.TransferRequest, $"{player.Name} getmək istəyini geri götürdü",
                    $"Əhvalı yenidən yaxşıdır ({player.Morale}). Qiyməti əvvəlki kimidir, müqaviləni də yeniləyə bilər.",
                    clubId);
        }
    }

    /// <summary>A player who was promised a game this week and did not get one.</summary>
    private async Task WriteBrokenPromisesAsync(
        Guid clubId, int week, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        var let = await db.Players
            .Where(p => p.TeamId == clubId && p.PromiseBrokenWeek == week)
            .OrderBy(p => p.Name)
            .Select(p => new { p.Name, p.Morale })
            .ToListAsync(ct);

        foreach (var player in let)
            add(NewsKind.Promise, $"{player.Name} sözünüzü tutmadığınız üçün narazıdır",
                $"Oynayacağına söz vermişdiniz, amma oynamadı. Əhvalı {player.Morale}-ə düşdü və bu mövsüm "
                + "başqa sözə inanmayacaq.", clubId);
    }

    /// <summary>A stand the manager's club was building has opened this week.</summary>
    private async Task WriteStadiumAsync(
        Guid clubId, int weeksLeftBefore, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        if (weeksLeftBefore == 0)
            return;

        var club = await db.Teams
            .Where(t => t.Id == clubId)
            .Select(t => new { t.Name, t.Stands, t.StandWeeksLeft })
            .FirstOrDefaultAsync(ct);

        if (club is null || club.StandWeeksLeft > 0)
            return;

        var bigger = (int)Math.Round((Stadium.Capacity(club.Stands) - 1m) * 100m);
        add(NewsKind.Stadium, $"{club.Name}: yeni tribuna açıldı",
            $"Stadion indi başlanğıcdakından {bigger}% böyükdür; ev oyunlarının bilet gəliri də o qədər artır.", clubId);
    }

    private async Task WriteOffersAsync(
        Season season, int week, Guid clubId, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        // The offer's From side is the club selling: these are bids for his players.
        var offers = await db.TransferOffers
            .Where(o => o.SeasonId == season.Id
                        && o.FromTeamId == clubId
                        && o.WeekMade == week
                        && o.Status == OfferStatus.Pending)
            .Select(o => new { o.Amount, Player = o.Player.Name, o.ToTeamId })
            .ToListAsync(ct);

        if (offers.Count == 0)
            return;

        var suitorIds = offers.Select(o => o.ToTeamId).Distinct().ToList();
        var suitors = await db.Teams
            .Where(t => suitorIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name, ct);

        foreach (var offer in offers)
            add(NewsKind.Offer,
                $"{suitors.GetValueOrDefault(offer.ToTeamId, "Bir klub")} {offer.Player} üçün təklif göndərdi",
                $"{Money(offer.Amount)}. Təklifə Transfer səhifəsində cavab verə bilərsiniz.", clubId);
    }

    /// <summary>Reports that came in this week, with what the scout found.</summary>
    private async Task WriteScoutReportsAsync(
        Season season, int week, Guid club, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        var reports = await db.ScoutReports
            .Where(r => r.SeasonId == season.Id && r.ReadyYear == season.Year && r.ReadyWeek == week)
            .ToListAsync(ct);

        if (reports.Count == 0)
            return;

        var ids = reports.Select(r => r.PlayerId).ToList();
        var players = await db.Players
            .Include(p => p.Team)
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var report in reports)
        {
            if (!players.TryGetValue(report.PlayerId, out var player))
                continue;

            add(NewsKind.Scouting, $"Skaut hesabatı: {player.Name}",
                $"{player.Team.Name}, {player.Age} yaş. Reytinqi {player.Overall}, bazar dəyəri " +
                $"{Money(PlayerValuation.Of(player, player.Team.LeagueKey))}.", club);
        }
    }

    private async Task WriteTransfersAsync(
        Season season, int week, Guid? clubId, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        // The manager's own deals between two weeks carry the week he made them
        // in, the one already written up, so they are picked up here. Fee-free
        // moves of that week that are not loans are contracts running out,
        // which the summer has already told him about.
        var deals = await db.Transfers
            .Where(t => t.SeasonId == season.Id && t.Year == season.Year)
            .Where(t => (t.Week == week
                         && ((clubId != null && (t.FromTeamId == clubId || t.ToTeamId == clubId))
                             || t.Amount >= BigTransferFee))
                        || (t.Week == week - 1
                            && clubId != null
                            && (t.FromTeamId == clubId || t.ToTeamId == clubId)
                            && (t.Amount > 0 || t.IsLoan)))
            .OrderByDescending(t => t.Amount)
            .ToListAsync(ct);

        foreach (var deal in deals)
        {
            var fee = deal.Amount > 0 ? Money(deal.Amount) : "pulsuz";

            if (deal.IsLoan)
            {
                if (deal.ToTeamId == clubId)
                    add(NewsKind.Loan, $"{deal.PlayerName} icarəyə gəldi",
                        $"{deal.FromTeamName} onu mövsümün sonunadək verdi.", clubId);
                else if (deal.FromTeamId == clubId)
                    add(NewsKind.Loan, $"{deal.PlayerName} icarəyə getdi",
                        $"Mövsümün sonunadək {deal.ToTeamName} klubunda oynayacaq.", clubId);
                continue;
            }

            if (deal.ToTeamId == clubId)
                add(NewsKind.Signing, $"Yeni oyunçu: {deal.PlayerName}",
                    $"{deal.FromTeamName} klubundan gəldi, transfer haqqı: {fee}.", clubId);
            else if (deal.FromTeamId == clubId)
                add(NewsKind.Sale, $"{deal.PlayerName} satıldı",
                    $"{deal.ToTeamName} klubuna keçdi, transfer haqqı: {fee}.", clubId);
            else
                add(NewsKind.BigTransfer, $"{deal.PlayerName}: {deal.FromTeamName} → {deal.ToTeamName}",
                    $"Transfer haqqı: {fee}.", null);
        }
    }

    private async Task WriteWindowAsync(
        Season season, int week, int totalWeeks, Guid? clubId,
        Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        var winterOpens = TransferWindowRules.WinterOpensAt(totalWeeks);
        var winterCloses = winterOpens + TransferWindowRules.WinterLength - 1;

        if (week == TransferWindowRules.SummerLastWeek + 1 && week < winterOpens)
            add(NewsKind.Window, "Yay transfer pəncərəsi bağlandı",
                $"Qış pəncərəsi {winterOpens}. həftədə açılacaq.", null);

        if (week == winterOpens)
        {
            add(NewsKind.Window, "Qış transfer pəncərəsi açıldı",
                $"Pəncərə {winterCloses}. həftədən sonra bağlanır.", null);

            if (clubId is { } club)
            {
                var ending = await db.Players
                    .CountAsync(p => p.TeamId == club && p.ContractYears <= 1, ct);

                if (ending > 0)
                    add(NewsKind.Contracts, $"{ending} oyunçunun müqaviləsi bu mövsüm bitir",
                        "Onları Klub səhifəsində yeniləyə bilərsiniz, yoxsa yayda pulsuz gedəcəklər.", club);
            }
        }

        if (week == winterCloses + 1)
            add(NewsKind.Window, "Qış transfer pəncərəsi bağlandı",
                "Növbəti pəncərə mövsümdən sonra, yayda açılacaq.", null);
    }

    /// <summary>The clubs that want the manager, as one item.</summary>
    private async Task WriteJobOffersAsync(
        Season season, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        if (season.JobOffers.Count == 0)
            return;

        var ids = season.JobOffers;
        var names = await db.Teams
            .Where(t => ids.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name, ct);
        var list = string.Join(", ", ids.Where(names.ContainsKey).Select(id => names[id]));

        add(NewsKind.JobOffer,
            season.SackedBy is null ? "Başqa klublar sizi istəyir" : "Sizə iş təklif edən klublar var",
            $"{list}. Təklifi karyera səhifəsində qəbul edə bilərsiniz.", null);
    }

    private static void WriteBoard(
        Season season, Before before, Guid clubId, Action<NewsKind, string, string?, Guid?> add)
    {
        if (season.SackedBy is { } club && before.SackedBy is null)
        {
            add(NewsKind.Dismissed, $"{club} sizi işdən çıxardı",
                "İdarə heyətinin etimadı tükəndi. İş təklif edən klublardan birini seçə bilərsiniz.", clubId);
            return;
        }

        var was = before.Confidence;
        var now = season.BoardConfidence;
        var goal = season.BoardTargetRank > 0
            ? $" Hədəf: {season.BoardTargetRank}. yer və ya yuxarı."
            : string.Empty;

        if (was >= BoardLastWarning && now < BoardLastWarning)
            add(NewsKind.Board, "İdarə heyəti son xəbərdarlıq edir",
                $"Etimad: {now}/100. Nəticələr düzəlməsə, işdən çıxarılacaqsınız.{goal}", clubId);
        else if (was >= BoardWorried && now < BoardWorried)
            add(NewsKind.Board, "İdarə heyəti nəticələrdən narahatdır",
                $"Etimad: {now}/100.{goal}", clubId);
        else if (was < BoardPleased && now >= BoardPleased)
            add(NewsKind.Board, "İdarə heyəti işinizdən razıdır",
                $"Etimad: {now}/100.", clubId);
    }

    private async Task WriteTrophiesAsync(
        Season season, int week, Guid? clubId, Action<NewsKind, string, string?, Guid?> add, CancellationToken ct)
    {
        // A league is decided in the week of its last fixture, once every
        // round is in.
        var leagues = await db.Competitions
            .Where(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.League
                        && c.CurrentWeek > 2 * (c.TeamCount - 1)
                        && db.Matches.Where(m => m.CompetitionId == c.Id).Max(m => (int?)m.WeekNumber) == week)
            .ToListAsync(ct);

        foreach (var league in leagues)
        {
            var teamIds = await db.CompetitionEntries
                .Where(e => e.CompetitionId == league.Id)
                .Select(e => e.TeamId)
                .ToListAsync(ct);
            var teams = await db.Teams.Where(t => teamIds.Contains(t.Id)).ToListAsync(ct);
            var matches = await db.Matches
                .Where(m => m.CompetitionId == league.Id && m.IsPlayed)
                .ToListAsync(ct);

            if (standings.Calculate(teams, matches).FirstOrDefault() is not { } top)
                continue;

            var champion = teams.First(t => t.Id == top.TeamId);
            var mine = champion.Id == clubId;

            add(NewsKind.Trophy,
                mine ? $"Çempionsunuz! {champion.Name} {league.Name} qalibidir" : $"{champion.Name} {league.Name} çempionu oldu",
                $"{top.Points} xal, {top.Won} qələbə.", mine ? clubId : null);
        }

        var cupsDecided = await db.Matches
            .Where(m => m.Competition.SeasonId == season.Id
                        && m.Competition.Kind != CompetitionKind.League
                        && m.Competition.WinnerTeamId != null)
            .GroupBy(m => m.CompetitionId)
            .Select(g => new { CompetitionId = g.Key, LastWeek = g.Max(m => m.WeekNumber) })
            .Where(g => g.LastWeek == week)
            .Select(g => g.CompetitionId)
            .ToListAsync(ct);

        if (cupsDecided.Count == 0)
            return;

        var cups = await db.Competitions
            .Where(c => cupsDecided.Contains(c.Id))
            .Select(c => new { c.Name, c.Kind, Winner = c.WinnerTeamId!.Value })
            .ToListAsync(ct);
        var winnerIds = cups.Select(c => c.Winner).ToList();
        var names = await db.Teams
            .Where(t => winnerIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name, ct);

        foreach (var cup in cups.OrderBy(c => c.Name, StringComparer.Ordinal))
        {
            var mine = cup.Winner == clubId;
            var winner = names.GetValueOrDefault(cup.Winner, "?");

            // A play-off is won for the place it gives, not for a cup.
            if (cup.Kind == CompetitionKind.PromotionPlayoff)
            {
                add(NewsKind.Promotion,
                    mine ? $"Pley-off sizindir! {winner} yüksəlir" : $"{winner} {cup.Name} qalibi oldu və yüksəlir",
                    null, mine ? clubId : null);
                continue;
            }

            add(NewsKind.Trophy,
                mine ? $"Kubok sizindir! {winner} {cup.Name} qalibidir" : $"{winner} {cup.Name} qalibi oldu",
                null, mine ? clubId : null);
        }
    }

    private async Task SaveAsync(Guid seasonId, List<NewsItem> items, CancellationToken ct)
    {
        if (items.Count == 0)
            return;

        db.NewsItems.AddRange(items);
        await db.SaveChangesAsync(ct);

        var excess = await db.NewsItems.CountAsync(n => n.SeasonId == seasonId, ct) - MaxItemsPerSave;
        if (excess <= 0)
            return;

        var oldest = await db.NewsItems
            .Where(n => n.SeasonId == seasonId)
            .OrderBy(n => n.Year).ThenBy(n => n.Week).ThenBy(n => n.CreatedAt)
            .Take(excess)
            .ToListAsync(ct);

        db.NewsItems.RemoveRange(oldest);
        await db.SaveChangesAsync(ct);
    }

    private static NewsItem New(
        Season season, int week, NewsKind kind, string headline, string? body, Guid? teamId, DateTime createdAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            SeasonId = season.Id,
            Year = season.Year,
            Week = week,
            Kind = kind,
            Headline = Clip(headline, 160),
            Body = body is null ? null : Clip(body, 400),
            TeamId = teamId,
            // A millisecond apart, so items written in one go keep their order;
            // PostgreSQL keeps microseconds, which a tick would fall below.
            CreatedAt = createdAt
        };

    private static string Clip(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";

    /// <summary>What a goal asks, as the board puts it. Mirrors `lib/board.ts`.</summary>
    public static string GoalText(BoardGoal goal) => goal switch
    {
        BoardGoal.Title => "Çempion olmaq",
        BoardGoal.TopFour => "İlk dördlükdə bitirmək",
        BoardGoal.TopHalf => "Cədvəlin yuxarı yarısında bitirmək",
        BoardGoal.Survive => "Son üç yerdən yuxarıda bitirmək",
        BoardGoal.Promotion => "Yüksəlmək: ilk üçlükdə bitirmək",
        _ => "Hədəf yoxdur"
    };

    /// <summary>A fee as the frontend prints it: €27.7M, €750K. Mirrors `lib/money.ts`.</summary>
    public static string Money(decimal amount)
    {
        if (amount >= 1_000_000m)
        {
            var millions = amount / 1_000_000m;
            return millions % 1 == 0
                ? $"€{millions.ToString("0", CultureInfo.InvariantCulture)}M"
                : $"€{Math.Round(millions, 1).ToString("0.0", CultureInfo.InvariantCulture)}M";
        }

        if (amount >= 1_000m)
            return $"€{Math.Round(amount / 1_000m).ToString("0", CultureInfo.InvariantCulture)}K";

        return $"€{Math.Round(amount).ToString("0", CultureInfo.InvariantCulture)}";
    }
}
