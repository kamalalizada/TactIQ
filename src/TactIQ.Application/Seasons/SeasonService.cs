using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Careers;
using TactIQ.Application.DomesticCups;
using TactIQ.Application.Europe;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Scouting;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Application.Finances;
using TactIQ.Application.News;
using TactIQ.Application.Playoffs;
using TactIQ.Application.Statistics;
using TactIQ.Application.Transfers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Seasons;

public class SeasonService(
    IAppDbContext db,
    IScheduleGenerator scheduleGenerator,
    ITeamFactory teamFactory,
    IMatchEngine matchEngine,
    IStandingsCalculator standingsCalculator,
    IStatisticsCalculator statisticsCalculator) : ISeasonService
{
    /// <summary>The domestic leagues every season is made up of, each with its tier.</summary>
    private static readonly (string Country, string Name, int Division)[] Leagues =
    [
        ("England", "Premier League", 1),
        ("Spain", "LaLiga", 1),
        ("Turkey", "Super Lig", 1),
        ("Italy", "Serie A", 1),
        ("Germany", "Bundesliga", 1),
        ("France", "Ligue 1", 1),
        ("Netherlands", "Eredivisie", 1),
        ("Portugal", "Liga Portugal", 1),
        ("Belgium", "Pro League", 1),
        ("Scotland", "Scottish Premiership", 1),
        ("Austria", "Austrian Bundesliga", 1),
        ("Switzerland", "Swiss Super League", 1),
        ("Denmark", "Danish Superliga", 1),
        ("England", "Championship", 2),
        ("Spain", "Segunda Division", 2),
        ("Italy", "Serie B", 2),
        ("Germany", "2. Bundesliga", 2),
        ("France", "Ligue 2", 2)
    ];

    public async Task<SeasonSummaryDto> CreateAsync(string userId, CreateSeasonRequest request, CancellationToken ct = default)
    {
        var season = new Season
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = request.Name,
            GameMode = request.GameMode,
            CreatedAt = DateTime.UtcNow,
            // A new save keeps its achievements from the start, so each is news.
            AchievementsJson = "[]"
        };

        foreach (var (country, name, division) in Leagues)
        {
            // A league whose clubs are listed ahead of their players sits out
            // until every squad is in.
            if (!teamFactory.HasLeague(country, division))
                continue;

            var teams = teamFactory.CreateLeagueTeams(season.Id, country, division);
            season.Teams.AddRange(teams);

            foreach (var (id, rank) in Wages.ExpectedFinishes(teams))
            {
                var team = teams.First(t => t.Id == id);
                team.ExpectedFinish = rank;
                ClubStaff.SetForComputer(team, rank, teams.Count);
            }

            var competition = new Competition
            {
                Id = Guid.NewGuid(),
                SeasonId = season.Id,
                Name = name,
                Country = country,
                Division = division,
                Kind = CompetitionKind.League,
                TeamCount = teams.Count,
                CurrentWeek = 1
            };

            competition.Entries = teams
                .Select(t => new CompetitionEntry { CompetitionId = competition.Id, TeamId = t.Id })
                .ToList();

            competition.Matches = scheduleGenerator
                .Generate(teams.Select(t => t.Id).ToList())
                .Select(f => new Match
                {
                    CompetitionId = competition.Id,
                    WeekNumber = f.WeekNumber,
                    HomeTeamId = f.HomeTeamId,
                    AwayTeamId = f.AwayTeamId
                })
                .ToList();

            season.Competitions.Add(competition);
        }

        SpreadRounds(season.Competitions);

        // Europe and the cups are drawn from the strongest clubs: a new save
        // has no table to go on yet. Europe looks only at the top flights; a
        // cup takes every club in the country.
        var byStrength = EuropeService.RankByStrength(season.Teams);

        season.Competitions.AddRange(EuropeService.CreateCompetitions(
            season.Id,
            EuropeService.RankByStrength(season.Teams.Where(t => t.Division == 1)),
            EuropeService.Describe(season.Teams),
            Random.Shared));

        season.Competitions.AddRange(DomesticCupService.CreateAll(
            season.Id,
            byStrength,
            DomesticCupService.SeasonLength(season.Competitions),
            Random.Shared));

        if (request.GameMode == GameMode.ManagerMode)
        {
            var club = request.UserTeamId is { } requested && season.Teams.FirstOrDefault(t => t.Id == requested) is { } chosen
                ? chosen
                : season.Teams[Random.Shared.Next(season.Teams.Count)];

            Board.Appoint(season, club, LeagueSizeOf(season.Competitions, club.Id));
        }

        db.Seasons.Add(season);
        await db.SaveChangesAsync(ct);

        return await BuildSummaryAsync(season, ct);
    }

    public async Task<IReadOnlyList<SeasonSummaryDto>> ListAsync(string userId, CancellationToken ct = default)
    {
        var seasons = await db.Seasons
            .AsNoTracking()
            .Include(s => s.Competitions)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);

        var summaries = new List<SeasonSummaryDto>(seasons.Count);
        foreach (var season in seasons)
            summaries.Add(await BuildSummaryAsync(season, ct));

        return summaries;
    }

    public async Task<SeasonSummaryDto?> GetAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await db.Seasons
            .AsNoTracking()
            .Include(s => s.Competitions)
            .FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct);

        return season is null ? null : await BuildSummaryAsync(season, ct);
    }

    public async Task<SeasonSummaryDto> UpdateSettingsAsync(
        string userId, Guid seasonId, SeasonSettingsRequest request, CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, tracked: true, ct);

        if (request.DecisiveMoments is { } moments)
            season.DecisiveMoments = moments;
        if (request.MomentSounds is { } sounds)
            season.MomentSounds = sounds;

        await db.SaveChangesAsync(ct);
        return (await GetAsync(userId, seasonId, ct))!;
    }

    public async Task<SeasonSummaryDto> SetUserTeamAsync(
        string userId,
        Guid seasonId,
        Guid teamId,
        CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, tracked: true, ct);

        if (season.GameMode != GameMode.ManagerMode)
            throw new InvalidOperationException("Klub yalnız menecer rejimində seçilir.");

        var team = await db.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == teamId && t.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("Bu klub bu mövsümdə yoxdur.");

        // Switching after kick-off would leave played matches credited to a club
        // the manager no longer runs, so the choice is locked once a week is in
        // — unless the board has dismissed him, when he needs a new job.
        var alreadyStarted = await db.Matches
            .AnyAsync(m => m.Competition.SeasonId == seasonId && m.IsPlayed, ct);

        if (alreadyStarted && season.SackedBy is null)
            throw new InvalidOperationException("Klubu yalnız mövsüm başlamazdan əvvəl seçmək olar.");

        if (season.SackedBy == team.Name)
            throw new InvalidOperationException("Sizi işdən çıxaran klub sizi geri götürməz.");

        // Only the first summer is a free choice. After that a manager goes
        // where he is wanted: a club that has offered him the job, or nowhere.
        var freeChoice = season.Year == 1 && !alreadyStarted;
        if (freeChoice)
            season.ManagerReputation = 0;
        else if (team.Id == season.UserTeamId)
            return await BuildSummaryAsync(season, ct);
        else if (!season.JobOffers.Contains(team.Id))
            throw new InvalidOperationException("Bu klub sizə iş təklif etməyib.");

        var leagues = await db.Competitions
            .Include(c => c.Entries)
            .Where(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.League)
            .ToListAsync(ct);

        // The club he leaves goes back to the computer's way of running it.
        if (season.UserTeamId is { } leaving && leaving != team.Id
            && await db.Teams.FirstOrDefaultAsync(t => t.Id == leaving, ct) is { } former)
            Board.HandBack(former);

        Board.Appoint(season, team, LeagueSizeOf(leagues, team.Id));
        await db.SaveChangesAsync(ct);

        return await BuildSummaryAsync(season, ct);
    }

    public async Task<TeamDto> SetInstructionsAsync(
        string userId,
        Guid seasonId,
        TeamInstructionsDto instructions,
        CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, tracked: true, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Tapşırıqları yalnız idarə etdiyiniz klub üçün vermək olar.");

        var team = await db.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == teamId && t.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("İdarə etdiyiniz klub bu mövsümdə tapılmadı.");

        instructions.ApplyTo(team.Instructions);
        await db.SaveChangesAsync(ct);

        return team.ToDto();
    }

    public async Task<TeamDto> SetTrainingAsync(
        string userId,
        Guid seasonId,
        InstructionLevel level,
        CancellationToken ct = default)
    {
        if (!Enum.IsDefined(level))
            throw new ArgumentException("Məşqin səviyyəsi yanlışdır.");

        var season = await EnsureSeasonAsync(userId, seasonId, tracked: true, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Məşqi yalnız idarə etdiyiniz klub üçün təyin etmək olar.");

        var team = await db.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == teamId && t.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("İdarə etdiyiniz klub bu mövsümdə tapılmadı.");

        team.Training = level;
        await db.SaveChangesAsync(ct);

        return team.ToDto();
    }

    public async Task<TeamDto> SetSetPieceTakersAsync(
        string userId,
        Guid seasonId,
        SetPieceTakersRequest request,
        CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, tracked: true, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Standart vəziyyətləri yalnız idarə etdiyiniz klub üçün təyin etmək olar.");

        var team = await db.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == teamId && t.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("İdarə etdiyiniz klub bu mövsümdə tapılmadı.");

        Guid? Check(Guid? playerId)
        {
            if (playerId is not { } id)
                return null;
            var player = team.Players.FirstOrDefault(p => p.Id == id)
                ?? throw new ArgumentException("Seçilən oyunçu klubunuzda deyil.");
            if (player.Position == Position.GK)
                throw new ArgumentException("Qapıçı standart vəziyyətləri vura bilməz.");
            return id;
        }

        // Checked together, so one refused name leaves all three as they were.
        var (corner, freeKick, penalty) =
            (Check(request.CornerTakerId), Check(request.FreeKickTakerId), Check(request.PenaltyTakerId));
        team.CornerTakerId = corner;
        team.FreeKickTakerId = freeKick;
        team.PenaltyTakerId = penalty;
        await db.SaveChangesAsync(ct);

        return team.ToDto();
    }

    public async Task<TeamDto> SetCaptainAsync(string userId, Guid seasonId, Guid playerId, CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, tracked: true, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Kapitanı yalnız idarə etdiyiniz klub üçün təyin etmək olar.");

        var team = await db.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == teamId && t.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("İdarə etdiyiniz klub bu mövsümdə tapılmadı.");

        var named = team.Players.FirstOrDefault(p => p.Id == playerId)
            ?? throw new ArgumentException("Seçilən oyunçu klubunuzda deyil.");
        var current = Captaincy.Of(team.Players, team.CaptainId);

        // The man who loses the armband feels it; the man who gets it is proud.
        if (current?.Id != named.Id)
        {
            if (current is not null)
                current.Morale = PlayerSpirit.ClampMorale(current.Morale + Captaincy.StrippedMorale);
            named.Morale = PlayerSpirit.ClampMorale(named.Morale + Captaincy.NamedMorale);
        }

        team.CaptainId = named.Id;
        await db.SaveChangesAsync(ct);

        return team.ToDto();
    }

    public async Task<TeamDto> SetLineupAsync(
        string userId,
        Guid seasonId,
        string formation,
        IReadOnlyList<LineupSpotRequest> starters,
        CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, tracked: true, ct);

        if (season.UserTeamId is not { } teamId)
            throw new InvalidOperationException("Heyəti yalnız idarə etdiyiniz klub üçün qurmaq olar.");

        if (!FormationRules.IsKnown(formation))
            throw new ArgumentException($"'{formation}' adlı düzülüş yoxdur.", nameof(formation));

        var starterIds = starters.Select(s => s.PlayerId).ToList();

        if (starterIds.Distinct().Count() != FormationRules.StarterCount
            || starters.Count != FormationRules.StarterCount)
            throw new InvalidOperationException(
                $"A line-up needs exactly {FormationRules.StarterCount} different players.");

        if (starters.Any(s => !PitchZones.IsOnPitch(s.X, s.Y)))
            throw new ArgumentException("İlk 11-in hər oyunçusu meydanda yer tutmalıdır.", nameof(starters));

        // The spot decides the job, so this is where a side with two keepers,
        // two left-backs or a back line of two is turned away.
        var roles = starters.ToDictionary(s => s.PlayerId, s => PitchZones.RoleAt(s.X, s.Y));

        if (LineupRules.Problem(roles.Values) is { } problem)
            throw new InvalidOperationException(problem);

        var team = await db.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == teamId && t.SeasonId == seasonId, ct)
            ?? throw new KeyNotFoundException("İdarə etdiyiniz klub bu mövsümdə tapılmadı.");

        var chosen = team.Players.Where(p => starterIds.Contains(p.Id)).ToList();

        if (chosen.Count != FormationRules.StarterCount)
            throw new InvalidOperationException("İlk 11-in hər oyunçusu sizin heyətinizdən olmalıdır.");

        if (chosen.FirstOrDefault(p => !p.IsAvailable) is { } unavailable)
            throw new InvalidOperationException($"{unavailable.Name} oynaya bilməz.");

        // Anyone may stand anywhere the rules above allow. A centre-back pushed
        // into midfield plays there, below his rating; that cost is the
        // punishment, rather than refusing the team sheet outright.
        //
        // The slot is still kept in the order the ids arrived, for anything
        // that reads the line-up by shirt rather than by spot.
        var spots = starters.ToDictionary(s => s.PlayerId);

        foreach (var player in team.Players)
        {
            if (!spots.TryGetValue(player.Id, out var spot))
            {
                player.LeaveLineup();
                continue;
            }

            player.IsStarter = true;
            player.LineupSlot = starterIds.IndexOf(player.Id) + 1;
            player.PitchX = spot.X;
            player.PitchY = spot.Y;
            player.LineupRole = roles[player.Id];
        }

        team.Formation = formation;
        await db.SaveChangesAsync(ct);

        return team.ToDto();
    }

    public async Task<IReadOnlyList<TeamDto>> GetTeamsAsync(string userId, Guid seasonId, string? country, CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, ct);
        var lens = await ScoutingLens.ForAsync(db, season, ct);

        var query = db.Teams
            .AsNoTracking()
            .Include(t => t.Players)
            .Where(t => t.SeasonId == seasonId);

        if (!string.IsNullOrWhiteSpace(country))
            query = query.Where(t => t.Country == country);

        var teams = await query.ToListAsync(ct);

        return teams
            .OrderBy(t => t.Country)
            .ThenBy(t => t.Name)
            .Select(lens.Show)
            .ToList();
    }

    public async Task<IReadOnlyList<StandingsRowDto>> GetStandingsAsync(string userId, Guid competitionId, CancellationToken ct = default)
    {
        var competition = await OwnedCompetitionAsync(userId, competitionId, ct);

        var teams = await EntrantsAsync(competition, ct);
        var matches = await db.Matches
            .AsNoTracking()
            .Where(m => m.CompetitionId == competitionId)
            .ToListAsync(ct);

        var logos = teams.ToDictionary(t => t.Id, t => t.LogoUrl);

        return standingsCalculator
            .Calculate(teams, matches)
            .Select(r => r.ToDto(logos.GetValueOrDefault(r.TeamId), StandingsForm.Of(r.TeamId, matches)))
            .ToList();
    }

    public async Task<IReadOnlyList<MatchDto>> GetFixturesAsync(string userId, Guid competitionId, int? week, CancellationToken ct = default)
    {
        var competition = await OwnedCompetitionAsync(userId, competitionId, ct);

        var query = db.Matches
            .AsNoTracking()
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Include(m => m.Events)
            .Where(m => m.CompetitionId == competitionId);

        // A league is browsed by round; its rounds sit on season weeks.
        if (week is { } w)
        {
            var seasonWeek = competition.Kind == CompetitionKind.League ? await RoundWeekAsync(competition, w, ct) : w;
            query = query.Where(m => m.WeekNumber == seasonWeek);
        }

        var matches = await query.OrderBy(m => m.WeekNumber).ThenBy(m => m.Id).ToListAsync(ct);
        var userTeamId = await UserTeamIdAsync(competition.SeasonId, ct);

        return matches.Select(m => m.ToDto(userTeamId)).ToList();
    }

    public async Task<IReadOnlyList<MatchDto>> GetTeamMatchesAsync(
        string userId, Guid seasonId, Guid teamId, CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, ct);
        if (!await db.Teams.AnyAsync(t => t.Id == teamId && t.SeasonId == seasonId, ct))
            throw new KeyNotFoundException("Komanda tapılmadı.");

        // The goals are on the scoreline; the timeline stays on the match page.
        var matches = await db.Matches
            .AsNoTracking()
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Where(m => m.Competition.SeasonId == seasonId && (m.HomeTeamId == teamId || m.AwayTeamId == teamId))
            .OrderBy(m => m.WeekNumber).ThenBy(m => m.Day)
            .ToListAsync(ct);

        return matches.Select(m => m.ToDto(season.UserTeamId)).ToList();
    }

    public async Task<SimulateWeekResult> SimulateWeekAsync(
        string userId,
        Guid competitionId,
        bool includeUserMatch = false,
        CancellationToken ct = default)
    {
        var competition = await OwnedCompetitionAsync(userId, competitionId, tracked: true, ct);

        if (competition.Kind != CompetitionKind.League)
            throw new InvalidOperationException("Həftə-həftə yalnız ölkə liqası oynanılır.");

        if (competition.IsFinished)
            throw new InvalidOperationException("Bu liqa artıq bitib.");

        // With Europe in the week, one league cannot move on by itself: its
        // clubs' midweek matches belong to the same week.
        if (await Europe.HasNewFormatAsync(competition.SeasonId, ct))
            throw new InvalidOperationException("Bu mövsümdə həftə bütün liqalar üçün birlikdə oynanılır.");

        var userTeamId = await UserTeamIdAsync(competition.SeasonId, ct);
        var roundWeek = await RoundWeekAsync(competition, competition.CurrentWeek, ct);
        var result = await PlayWeekAsync(competition, roundWeek, userTeamId, includeUserMatch, dailyRecovery: false, ct)
                     ?? throw new InvalidOperationException("Bu həftə liqada matç yoxdur.");

        await PayIfFinishedAsync(competition, ct);
        await db.SaveChangesAsync(ct);

        var season = await EnsureSeasonAsync(userId, competition.SeasonId, tracked: true, ct);
        await AdvanceSeasonWeekAsync(season, ct);

        return result;
    }

    public async Task<IReadOnlyList<SimulateWeekResult>> SimulateAllLeaguesAsync(
        string userId,
        Guid seasonId,
        bool includeUserMatch = false,
        CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, tracked: true, ct);

        var leagues = await db.Competitions
            .Where(c => c.SeasonId == seasonId && c.Kind == CompetitionKind.League)
            .ToListAsync(ct);

        var results = new List<SimulateWeekResult>();
        var week = season.CurrentWeek + 1;

        // Condition comes back by the day: everyone rests between the
        // week's playing days, whether or not they played on them.
        var everyone = await db.Players
            .Where(p => db.Teams.Any(t => t.Id == p.TeamId && t.SeasonId == seasonId))
            .ToListAsync(ct);

        // Only the clubs with a midweek match need their rest counted out day
        // by day. The rest get the same days in one go before the league:
        // condition only rises between matches and stops at 100, so the sum
        // comes to the same, and the database is written once, not four times.
        var midweek = await MidweekTeamsAsync(seasonId, week, ct);
        var busy = everyone.Where(p => midweek.Contains(p.TeamId)).ToList();
        var idle = everyone.Where(p => !midweek.Contains(p.TeamId)).ToList();

        // Each club's fitness coach sets how fast its players come back.
        var fitness = await db.Teams
            .Where(t => t.SeasonId == seasonId)
            .ToDictionaryAsync(t => t.Id, t => t.FitnessStaff, ct);
        int FitnessOf(Guid teamId) => fitness.GetValueOrDefault(teamId, ClubStaff.Ordinary);

        foreach (var day in SeasonCalendar.EuropeDays)
        {
            SquadAftermath.RecoverDays(busy, SeasonCalendar.RestDaysBefore(day), FitnessOf);
            results.AddRange(await Europe.PlayDayAsync(season, week, day, includeUserMatch, ct));
            results.AddRange(await Cups.PlayDayAsync(season, week, day, includeUserMatch, ct));
        }

        SquadAftermath.RecoverDays(busy, SeasonCalendar.RestDaysBefore(SeasonCalendar.LeagueDay), FitnessOf);
        foreach (var day in SeasonCalendar.EuropeDays.Append(SeasonCalendar.LeagueDay))
            SquadAftermath.RecoverDays(idle, SeasonCalendar.RestDaysBefore(day), FitnessOf);

        // The week's training, between the last midweek night and the league:
        // only clubs told to train otherwise than normally are touched.
        var training = await db.Teams
            .Where(t => t.SeasonId == seasonId && t.Training != InstructionLevel.Normal)
            .ToListAsync(ct);
        foreach (var team in training)
            Training.ApplyWeek(team, everyone.Where(p => p.TeamId == team.Id));

        // A league with no round this week is resting, as on an international break.
        var leaguesThatPlayed = new HashSet<Guid>();
        foreach (var competition in leagues.Where(c => !c.IsFinished))
        {
            if (await PlayWeekAsync(competition, week, season.UserTeamId, includeUserMatch, dailyRecovery: true, ct) is { } played)
            {
                results.Add(played);
                leaguesThatPlayed.Add(competition.Id);
            }
        }

        // The week passes for the clubs whose league rested or has finished
        // too: a knock heals with time, so a three-week injury is three
        // weeks in a short league with free weeks as in the longest.
        var restingLeagues = leagues.Where(c => !leaguesThatPlayed.Contains(c.Id)).Select(c => c.Id).ToList();
        if (restingLeagues.Count > 0)
        {
            var resting = (await db.CompetitionEntries
                .Where(e => restingLeagues.Contains(e.CompetitionId))
                .Select(e => e.TeamId)
                .ToListAsync(ct)).ToHashSet();
            SquadAftermath.TickWeek(everyone.Where(p => resting.Contains(p.TeamId)), servesBans: false);
        }
        await db.SaveChangesAsync(ct);

        // The play-offs come after the leagues, on the league day; a second
        // division that has just finished draws its own for the weeks after.
        results.AddRange(await Playoffs.PlayDayAsync(season, week, SeasonCalendar.LeagueDay, includeUserMatch, ct));
        await Playoffs.DrawAsync(season, ct);

        foreach (var competition in leagues)
            await PayIfFinishedAsync(competition, ct);

        await db.SaveChangesAsync(ct);
        await AdvanceSeasonWeekAsync(season, ct);

        return results;
    }

    /// <summary>
    /// The clubs with a match before the league day this week: Europe, a cup
    /// or one still owed from an earlier week, which is played on the first
    /// midweek night.
    /// </summary>
    private async Task<HashSet<Guid>> MidweekTeamsAsync(Guid seasonId, int week, CancellationToken ct)
    {
        var sides = await db.Matches
            .Where(m => m.Competition.SeasonId == seasonId
                        && m.Competition.Kind != CompetitionKind.League
                        && !m.IsPlayed
                        && m.Day < SeasonCalendar.LeagueDay
                        && m.WeekNumber <= week)
            .Select(m => new { m.HomeTeamId, m.AwayTeamId })
            .ToListAsync(ct);

        return sides.SelectMany(m => new[] { m.HomeTeamId, m.AwayTeamId }).ToHashSet();
    }

    /// <summary>
    /// Hands out the end-of-season money the week a league finishes. It is
    /// safe to call on a league that has already been paid, which is what lets
    /// it sit on the simulation path without a check at every call site.
    /// </summary>
    private Task PayIfFinishedAsync(Competition competition, CancellationToken ct) =>
        new SeasonPayout(db, standingsCalculator).PayLeagueAsync(competition, ct);

    /// <summary>
    /// Moves the save on a week and lets the market run.
    ///
    /// The season carries its own week because the transfer window is one thing
    /// for the whole save: a manager following three leagues at once should not
    /// find the market open in one of them and shut in another.
    /// </summary>
    private async Task AdvanceSeasonWeekAsync(Season season, CancellationToken ct)
    {
        season.CurrentWeek++;

        // The window is set against the longest league, as Europe and the
        // cups are, so it opens in the same week whatever order the leagues
        // happen to be read in.
        var totalWeeks = await SeasonCalendar.LengthAsync(db, season.Id, ct);

        await db.SaveChangesAsync(ct);

        // Wages are paid before the market opens, so a club buys with what it
        // has left after this week's bill.
        await new ClubAccounts(db).PayWeekAsync(season.Id, ct);
        var before = Newsroom.Take(season,
            await Newsroom.RequestsAtAsync(db, season.UserTeamId, ct),
            await Newsroom.StandWeeksLeftAsync(db, season.UserTeamId, ct));
        await JudgeManagerAsync(season, ct);
        await WeighTransferRequestsAsync(season, ct);
        await new ClubAccounts(db).BuildWeekAsync(season.Id, ct);
        await db.SaveChangesAsync(ct);

        await new TransferMarketRunner(db)
            .RunWeekAsync(season, totalWeeks, Random.Shared, ct);

        // The week's closing budget, once the market has had its say.
        if (season.UserTeamId is { } managed && await db.Teams.FindAsync([managed], ct) is { } managedClub)
        {
            BudgetHistory.Record(season, managedClub, season.CurrentWeek - 1);
            await db.SaveChangesAsync(ct);
        }

        // Last, so the feed sees the week whole: its matches, the board's
        // verdict and the deals the market made.
        await new Newsroom(db, standingsCalculator).WriteWeekAsync(season, totalWeeks, before, ct);
    }

    /// <summary>
    /// Whether the manager's unhappy players have had enough, or have come
    /// round. Before the market, so a request made this week draws its bids
    /// this week.
    /// </summary>
    private async Task WeighTransferRequestsAsync(Season season, CancellationToken ct)
    {
        if (season.UserTeamId is not { } clubId)
            return;

        var club = await db.Teams
            .Include(t => t.Players)
            .FirstOrDefaultAsync(t => t.Id == clubId, ct);

        if (club is not null)
            TransferRequests.Week(club);
    }

    /// <summary>The number of clubs in the league a club plays in.</summary>
    private static int LeagueSizeOf(IEnumerable<Competition> competitions, Guid teamId) =>
        competitions
            .Where(c => c.Kind == CompetitionKind.League && c.Entries.Any(e => e.TeamId == teamId))
            .Select(c => c.TeamCount)
            .FirstOrDefault();

    /// <summary>
    /// The board looks at the table after each league round, once the first
    /// weeks are past, and a manager whose club sits far enough below the goal
    /// for long enough is dismissed.
    /// </summary>
    private async Task JudgeManagerAsync(Season season, CancellationToken ct)
    {
        if (season.GameMode != GameMode.ManagerMode || season.UserTeamId is not { } teamId
            || season.BoardTargetRank <= 0 || season.CurrentWeek < Board.FirstJudgedWeek)
            return;

        // A trophy counts before the table does, so the week a cup is won is
        // never the week the manager is sacked.
        var trophies = await Board.TrophiesWonAsync(db, season.Id, teamId, season.CurrentWeek, ct);
        season.BoardConfidence = Board.Clamp(season.BoardConfidence + trophies.Sum(Board.TrophyBonus));

        var league = await db.Competitions
            .Include(c => c.Entries)
            .FirstOrDefaultAsync(c => c.SeasonId == season.Id && c.Kind == CompetitionKind.League
                                      && c.Entries.Any(e => e.TeamId == teamId), ct);

        // Only the weeks the league is played in: a short league's free
        // weeks leave the table as it was, and the board judges a table,
        // not the calendar.
        if (league is null)
            return;

        var roundThisWeek = await db.Matches
            .AnyAsync(m => m.CompetitionId == league.Id && m.WeekNumber == season.CurrentWeek, ct);
        if (!roundThisWeek)
            return;

        var ids = league.Entries.Select(e => e.TeamId).ToList();
        var clubs = await db.Teams.Where(t => ids.Contains(t.Id)).ToListAsync(ct);
        var played = await db.Matches
            .AsNoTracking()
            .Where(m => m.CompetitionId == league.Id && m.IsPlayed)
            .ToListAsync(ct);

        var rank = standingsCalculator.Calculate(clubs, played).First(r => r.TeamId == teamId).Rank;
        var club = clubs.First(c => c.Id == teamId);

        season.BoardConfidence = Board.Clamp(season.BoardConfidence
            + Board.WeeklyChange(rank, season.BoardTargetRank, club.Budget < 0));

        if (Board.Dismisses(season.BoardConfidence, seasonEnd: false))
        {
            if (season.ManagerReputation == 0)
                season.ManagerReputation = JobMarket.Initial(
                    (await JobMarket.ClubsAsync(db, season.Id, ct)).FirstOrDefault(c => c.Id == club.Id).Strength);
            await JobMarket.DismissAsync(db, season, club, ct);
        }
    }

    /// <summary>How many of each kind a search returns; a longer list is noise.</summary>
    private const int SearchLimit = 6;

    public async Task<SearchResultDto> SearchAsync(
        string userId, Guid seasonId, string query, CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, ct);

        var term = query?.Trim() ?? string.Empty;

        // A single letter matches half the game, which is no use to anybody.
        if (term.Length < 2)
            return new SearchResultDto([], []);

        var lowered = term.ToLowerInvariant();

        var teams = await db.Teams
            .AsNoTracking()
            .Include(t => t.Players)
            .Where(t => t.SeasonId == seasonId && t.Name.ToLower().Contains(lowered))
            .OrderBy(t => t.Name)
            .Take(SearchLimit)
            .ToListAsync(ct);

        var players = await db.Players
            .AsNoTracking()
            .Include(p => p.Team)
            .Where(p => p.Team.SeasonId == seasonId && p.Name.ToLower().Contains(lowered))
            // The best match first: a manager searching a name wants the player
            // he has heard of, not the reserve who shares a surname.
            .OrderByDescending(p => p.Overall)
            .Take(SearchLimit)
            .ToListAsync(ct);

        var lens = await ScoutingLens.ForAsync(db, season, ct);

        return new SearchResultDto(
            teams
                .Select(t => new TeamHitDto(t.Id, t.Name, t.Country, t.LogoUrl, t.TeamOverall))
                .ToList(),
            players
                .Select(p => new PlayerHitDto(
                    p.Id, p.Name, p.Position, p.Role, p.Age, lens.Overall(p, p.Team),
                    p.TeamId, p.Team.Name, p.Team.LogoUrl,
                    p.TeamId == season.UserTeamId,
                    !lens.Knows(p, p.Team)))
                .ToList());
    }

    public async Task<Live.MomentRecordDto> GetMomentRecordAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await EnsureSeasonAsync(userId, seasonId, tracked: false, ct);
        if (season.UserTeamId is not { } club)
            return Live.MomentRecord.Of(Guid.Empty, []);

        var matches = await db.Matches
            .AsNoTracking()
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed && m.StatisticsJson != null
                        && (m.HomeTeamId == club || m.AwayTeamId == club))
            .Select(m => new Live.MomentSource(
                m.Id, m.WeekNumber, m.Day, m.HomeTeamId, m.HomeTeam.Name, m.AwayTeam.Name, m.StatisticsJson))
            .ToListAsync(ct);

        return Live.MomentRecord.Of(club, matches);
    }

    public async Task<LeagueStatisticsDto> GetStatisticsAsync(string userId, Guid seasonId, Guid? competitionId, CancellationToken ct = default)
    {
        await EnsureSeasonAsync(userId, seasonId, ct);

        var teamQuery = db.Teams
            .AsNoTracking()
            .Include(t => t.Players)
            .Where(t => t.SeasonId == seasonId);

        var matchQuery = db.Matches
            .AsNoTracking()
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Include(m => m.Events)
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed);

        if (competitionId is { } id)
        {
            // Narrow the squads too, or players from other leagues appear in the
            // charts on nothing but an appearance count.
            teamQuery = teamQuery.Where(t => db.CompetitionEntries.Any(e => e.CompetitionId == id && e.TeamId == t.Id));
            matchQuery = matchQuery.Where(m => m.CompetitionId == id);
        }

        return statisticsCalculator.Calculate(
            await teamQuery.ToListAsync(ct),
            await matchQuery.ToListAsync(ct));
    }

    public async Task<HeadToHeadSummary> GetHeadToHeadAsync(string userId, Guid seasonId, Guid teamAId, Guid teamBId, CancellationToken ct = default)
    {
        await EnsureSeasonAsync(userId, seasonId, ct);

        var teams = await db.Teams
            .AsNoTracking()
            .Where(t => t.SeasonId == seasonId && (t.Id == teamAId || t.Id == teamBId))
            .ToListAsync(ct);

        var teamA = teams.FirstOrDefault(t => t.Id == teamAId)
                    ?? throw new KeyNotFoundException("Komanda tapılmadı.");
        var teamB = teams.FirstOrDefault(t => t.Id == teamBId)
                    ?? throw new KeyNotFoundException("Komanda tapılmadı.");

        var matches = await db.Matches
            .AsNoTracking()
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .Where(m => m.Competition.SeasonId == seasonId && m.IsPlayed)
            .ToListAsync(ct);

        return statisticsCalculator.HeadToHead(teamA, teamB, matches);
    }

    public async Task<bool> DeleteAsync(string userId, Guid seasonId, CancellationToken ct = default)
    {
        var season = await db.Seasons.FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct);
        if (season is null)
            return false;

        db.Seasons.Remove(season);
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Plays the league's fixtures of this season week, leaving the manager's
    /// own match for them to play live. A week the league has no round in
    /// gives nothing back and leaves its round where it was.
    /// </summary>
    private async Task<SimulateWeekResult?> PlayWeekAsync(
        Competition competition,
        int week,
        Guid? userTeamId,
        bool includeUserMatch,
        bool dailyRecovery,
        CancellationToken ct)
    {
        var round = competition.CurrentWeek;

        var matches = await db.Matches
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam).ThenInclude(t => t.Players)
            .Include(m => m.AwayTeam).ThenInclude(t => t.Players)
            .Include(m => m.Events)
            .Where(m => m.CompetitionId == competition.Id && m.WeekNumber == week)
            .ToListAsync(ct);

        if (matches.Count == 0)
            return null;

        var simulated = new List<Match>();
        Match? pendingUserMatch = null;

        foreach (var match in matches)
        {
            // The manager's own match is normally left for them to play out
            // live; when they ask for it to be settled, it is simulated too.
            if (IsUserMatch(match, userTeamId) && !includeUserMatch)
            {
                pendingUserMatch = match;
                continue;
            }

            if (!match.IsPlayed)
                ApplyResult(match, matchEngine.SimulateInstant(match.HomeTeam, match.AwayTeam, userTeamId));

            simulated.Add(match);
        }

        var weekComplete = pendingUserMatch is null || pendingUserMatch.IsPlayed;
        if (weekComplete)
        {
            competition.CurrentWeek = round + 1;
            await RecoverSquadsAsync(competition, dailyRecovery, ct);
        }

        return new SimulateWeekResult(
            competition.Id,
            round,
            simulated.Select(m => m.ToDto(userTeamId)).ToList(),
            pendingUserMatch?.IsPlayed == false ? pendingUserMatch.ToDto(userTeamId) : null,
            competition.CurrentWeek,
            competition.IsFinished);
    }

    /// <summary>
    /// Ticks down bans and knocks and gives everyone some condition back, for
    /// the clubs that just played.
    ///
    /// Only this competition's clubs: a season runs three leagues, and
    /// recovering all of them each time a league played a week healed every
    /// injury three times over. A four-match knock was gone before the manager
    /// saw it.
    /// </summary>
    /// <param name="dailyRecovery">
    /// Whether condition has already come back day by day this week, in which
    /// case only bans and knocks tick down here.
    /// </param>
    private async Task RecoverSquadsAsync(Competition competition, bool dailyRecovery, CancellationToken ct)
    {
        var squads = await db.Players
            .Where(p => db.CompetitionEntries
                .Any(e => e.CompetitionId == competition.Id && e.TeamId == p.TeamId))
            .ToListAsync(ct);

        if (dailyRecovery)
            SquadAftermath.TickWeek(squads);
        else
            SquadAftermath.RecoverWeek(squads);
    }

    private EuropeService Europe => new(db, matchEngine, standingsCalculator);

    private DomesticCupService Cups => new(db, matchEngine, standingsCalculator);

    private PlayoffService Playoffs => new(db, matchEngine, standingsCalculator);

    private static bool IsUserMatch(Match match, Guid? userTeamId) =>
        userTeamId is not null && (match.HomeTeamId == userTeamId || match.AwayTeamId == userTeamId);

    internal static void ApplyResult(Match match, MatchSimulationResult result)
    {
        match.HomeGoals = result.HomeGoals;
        match.AwayGoals = result.AwayGoals;
        match.IsPlayed = true;
        match.StatisticsJson = MatchStatisticsStore.Write(result.Statistics);

        foreach (var e in result.Events)
        {
            // Id and MatchId are left to EF: assigning them makes the change tracker
            // treat these new rows as existing ones and emit UPDATEs instead of INSERTs.
            match.Events.Add(new MatchEvent
            {
                Minute = e.Minute,
                EventType = e.EventType,
                TeamId = e.TeamId,
                PlayerId = e.PlayerId,
                AssistPlayerId = e.AssistPlayerId,
                Description = e.Description
            });
        }

        SquadAftermath.Apply(match, result.Aftermath);

        PayResult(match);
    }

    /// <summary>
    /// Pays both clubs what the result was worth.
    ///
    /// Only league matches pay per result: a cup run is paid for the round it
    /// reaches, not match by match, so a club cannot earn twice for the same
    /// tie. The money goes in as the match is settled, wherever it was settled
    /// from — a simulated week, a cup round, or the manager's own live match.
    /// </summary>
    public static void PayResult(Match match)
    {
        if (match.Competition is not { Kind: CompetitionKind.League } league)
            return;

        var home = PrizeMoney.ForResult(league.LeagueKey, match.HomeGoals, match.AwayGoals);
        var away = PrizeMoney.ForResult(league.LeagueKey, match.AwayGoals, match.HomeGoals);

        match.HomeTeam.Budget += home;
        match.HomeTeam.Ledger.Prizes += home;
        match.AwayTeam.Budget += away;
        match.AwayTeam.Ledger.Prizes += away;
    }

    private async Task<SeasonSummaryDto> BuildSummaryAsync(Season season, CancellationToken ct)
    {
        var winnerIds = season.Competitions
            .Where(c => c.WinnerTeamId is not null)
            .Select(c => c.WinnerTeamId!.Value)
            .ToList();

        if (season.UserTeamId is { } userTeam)
            winnerIds.Add(userTeam);

        var names = winnerIds.Count == 0
            ? []
            : await db.Teams
                .AsNoTracking()
                .Where(t => winnerIds.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, t => t.Name, ct);

        var competitions = season.Competitions
            .OrderBy(c => c.Kind)
            .ThenBy(c => c.Country)
            .ThenBy(c => c.Division)
            .Select(c => c.ToSummary(
                c.WinnerTeamId is { } id ? names.GetValueOrDefault(id) : null,
                c.Kind == CompetitionKind.League ? ZonesFor(c, season.Competitions) : null))
            .ToList();

        var userTeamName = season.UserTeamId is { } team ? names.GetValueOrDefault(team) : null;

        return season.ToSummary(userTeamName, competitions);
    }

    /// <summary>The season week a league's round is played in, read from its fixtures.</summary>
    private async Task<int> RoundWeekAsync(Competition league, int round, CancellationToken ct) =>
        LeagueCalendar.WeekOfRound(
            await db.Matches.Where(m => m.CompetitionId == league.Id).Select(m => m.WeekNumber).Distinct().ToListAsync(ct),
            round);

    /// <summary>
    /// Puts every league's freshly drawn rounds on their season weeks, so a
    /// short league finishes with the longest rather than weeks before it.
    /// </summary>
    internal static void SpreadRounds(IEnumerable<Competition> competitions)
    {
        var leagues = competitions.Where(c => c.Kind == CompetitionKind.League).ToList();
        var length = SeasonCalendar.LeagueWeeks(leagues);

        foreach (var league in leagues)
            LeagueCalendar.Spread(league.Matches, league.TotalWeeks, length);
    }

    /// <summary>
    /// What each end of a league's table leads to this season. Europe goes by
    /// the top flight alone; a league goes down only where the season holds
    /// the tier below it, and up only from a second division.
    /// </summary>
    public static LeagueZonesDto ZonesFor(Competition league, IEnumerable<Competition> all)
    {
        var (ucl, uel, uecl) = league.Division == 1 && league.Country is { } country
            ? EuropeanAllocation.Slots(country)
            : (0, 0, 0);
        var hasLower = all.Any(c => c.Kind == CompetitionKind.League
                                    && c.Country == league.Country && c.Division == league.Division + 1);
        var hasUpper = all.Any(c => c.Kind == CompetitionKind.League
                                    && c.Country == league.Country && c.Division == league.Division - 1);

        return new LeagueZonesDto(
            ucl, uel, uecl,
            Promotion: hasUpper ? PromotionPlayoff.DirectPlaces : 0,
            Relegation: hasLower ? Promotion.Places : 0,
            Playoff: hasUpper ? PromotionPlayoff.Places : 0);
    }

    private async Task<List<Team>> EntrantsAsync(Competition competition, CancellationToken ct) =>
        await db.Teams
            .AsNoTracking()
            .Where(t => db.CompetitionEntries.Any(e => e.CompetitionId == competition.Id && e.TeamId == t.Id))
            .ToListAsync(ct);

    private async Task<Guid?> UserTeamIdAsync(Guid seasonId, CancellationToken ct) =>
        await db.Seasons
            .AsNoTracking()
            .Where(s => s.Id == seasonId)
            .Select(s => s.UserTeamId)
            .FirstOrDefaultAsync(ct);

    private Task<Season> EnsureSeasonAsync(string userId, Guid seasonId, CancellationToken ct) =>
        EnsureSeasonAsync(userId, seasonId, tracked: false, ct);

    private async Task<Season> EnsureSeasonAsync(string userId, Guid seasonId, bool tracked, CancellationToken ct)
    {
        var query = tracked ? db.Seasons : db.Seasons.AsNoTracking();

        return await query.FirstOrDefaultAsync(s => s.Id == seasonId && s.UserId == userId, ct)
               ?? throw new KeyNotFoundException("Mövsüm tapılmadı.");
    }

    private Task<Competition> OwnedCompetitionAsync(string userId, Guid competitionId, CancellationToken ct) =>
        OwnedCompetitionAsync(userId, competitionId, tracked: false, ct);

    private async Task<Competition> OwnedCompetitionAsync(string userId, Guid competitionId, bool tracked, CancellationToken ct)
    {
        var query = tracked ? db.Competitions : db.Competitions.AsNoTracking();

        return await query.FirstOrDefaultAsync(c => c.Id == competitionId && c.Season.UserId == userId, ct)
               ?? throw new KeyNotFoundException("Turnir tapılmadı.");
    }
}
