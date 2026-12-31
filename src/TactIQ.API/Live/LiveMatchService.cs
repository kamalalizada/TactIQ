using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Scheduling;
using TactIQ.Application.Abstractions;
using TactIQ.Application.Live;
using TactIQ.Application.Seasons;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.API.Live;

public class LiveMatchService(
    IServiceScopeFactory scopeFactory,
    IMatchEngine matchEngine,
    IHubContext<MatchHub> hub,
    IConfiguration configuration,
    ILogger<LiveMatchService> logger) : ILiveMatchService
{
    private static readonly ConcurrentDictionary<Guid, LiveMatchSession> Sessions = new();

    /// <summary>Who started each running match: only he may see or steer it.</summary>
    private static readonly ConcurrentDictionary<Guid, string> Owners = new();
    private static readonly ConcurrentDictionary<Guid, CancellationTokenSource> Loops = new();

    /// <summary>Real milliseconds per simulated minute at 1x speed.</summary>
    private const int BaseTickIntervalMs = 1000;

    /// <summary>Extra real milliseconds at 1x after a minute with a goal, a penalty or a big chance.</summary>
    private const int BigMomentPauseMs = 2500;

    /// <summary>How often a match standing at a decisive moment checks whether its time is up.</summary>
    private const int MomentPollMs = 200;

    /// <summary>Every live match ticks in this one process, on a server with very little CPU.</summary>
    private readonly int _maxConcurrent = configuration.GetValue("LiveMatches:MaxConcurrent", 3);

    private static readonly Lock StartGate = new();

    public async Task<LiveStateDto> StartAsync(string userId, Guid matchId, StartLiveRequest request, CancellationToken ct = default)
    {
        if (Sessions.TryGetValue(matchId, out var running) && IsOwner(matchId, userId))
            return running.Snapshot();

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

        var match = await LoadMatchAsync(db, matchId, ct);
        var season = await db.Seasons.FirstOrDefaultAsync(s => s.Id == match.Competition.SeasonId, ct)
                     ?? throw new KeyNotFoundException("Mövsüm tapılmadı.");

        if (season.UserId != userId)
            throw new KeyNotFoundException("Matç tapılmadı.");

        if (season.UserTeamId is not { } userTeamId)
            throw new InvalidOperationException("Canlı matç yalnız menecer rejimində oynanılır.");

        if (match.HomeTeamId != userTeamId && match.AwayTeamId != userTeamId)
            throw new InvalidOperationException("Yalnız öz klubunuzun matçını canlı oynaya bilərsiniz.");

        if (match.IsPlayed)
            throw new InvalidOperationException("Bu matç artıq oynanılıb.");

        // A week is played in day order: a club's European night comes before
        // its weekend league match, so the later one waits for the earlier.
        var earlierMatchWaiting = await db.Matches.AnyAsync(m =>
            m.Id != match.Id
            && !m.IsPlayed
            && m.Competition.SeasonId == season.Id
            && m.WeekNumber == match.WeekNumber
            && m.Day < match.Day
            && (m.HomeTeamId == userTeamId || m.AwayTeamId == userTeamId), ct);

        if (earlierMatchWaiting)
            throw new InvalidOperationException("Əvvəlcə bu həftənin daha erkən matçını oynayın.");

        // The engine fields the club's own shape, so that is the one the
        // match's record names, whatever the page sent.
        var userTeam = match.HomeTeamId == userTeamId ? match.HomeTeam : match.AwayTeam;
        var formation = string.IsNullOrWhiteSpace(userTeam.Formation) ? request.Formation : userTeam.Formation;

        var session = new LiveMatchSession(
            match, userTeamId, request.Style, formation, request.SpeedMultiplier, matchEngine,
            decisiveMoments: request.DecisiveMoments ?? season.DecisiveMoments,
            tie: await TieDeciderAsync(db, match, ct));

        lock (StartGate)
        {
            if (Sessions.TryGetValue(matchId, out var started))
                return started.Snapshot();

            if (Sessions.Count >= _maxConcurrent)
            {
                throw new InvalidOperationException(
                    "Server hazırda doludur: eyni anda yalnız " + _maxConcurrent +
                    " canlı matç oynana bilər. Bir az sonra yenidən cəhd edin, ya da həftəni simulyasiya edin.");
            }

            Owners[matchId] = userId;
            Sessions[matchId] = session;
        }

        StartLoop(session);
        return session.Snapshot();
    }

    public LiveStateDto? GetState(string userId, Guid matchId) =>
        Sessions.TryGetValue(matchId, out var session) && IsOwner(matchId, userId) ? session.Snapshot() : null;

    private static bool IsOwner(Guid matchId, string userId) =>
        Owners.TryGetValue(matchId, out var owner) && owner == userId;

    public Task<LiveStateDto> UpdateTacticsAsync(string userId, Guid matchId, TacticsUpdateRequest request, CancellationToken ct = default)
    {
        var session = RequireSession(matchId, userId);

        if (request.Style is { } style)
            session.ApplyStyle(style);

        if (!string.IsNullOrWhiteSpace(request.Formation))
            session.ApplyFormation(request.Formation);

        if (request.Instructions is { } instructions)
            session.ApplyInstructions(instructions);

        if (request.Substitution is { } sub &&
            !session.TrySubstitute(sub.PlayerOutId, sub.PlayerInId, out var error))
        {
            throw new InvalidOperationException(error);
        }

        var snapshot = session.Snapshot();
        _ = BroadcastAsync(matchId, "TacticsUpdated", snapshot);
        return Task.FromResult(snapshot);
    }

    public LiveStateDto SetPaused(string userId, Guid matchId, bool paused)
    {
        var session = RequireSession(matchId, userId);

        if (paused)
            session.Pause();
        else
            session.Resume();

        var snapshot = session.Snapshot();
        _ = BroadcastAsync(matchId, "StatusChanged", snapshot);
        return snapshot;
    }

    public LiveStateDto TalkAtHalfTime(string userId, Guid matchId, TalkTone tone)
    {
        var session = RequireSession(matchId, userId);

        if (!session.TryTalk(tone, out var error))
            throw new InvalidOperationException(error);

        var snapshot = session.Snapshot();
        _ = BroadcastAsync(matchId, "StatusChanged", snapshot);
        return snapshot;
    }

    public LiveStateDto SetSpeed(string userId, Guid matchId, int speedMultiplier)
    {
        var session = RequireSession(matchId, userId);
        session.ApplySpeed(speedMultiplier);

        var snapshot = session.Snapshot();
        _ = BroadcastAsync(matchId, "StatusChanged", snapshot);
        return snapshot;
    }

    public async Task<LiveStateDto> AnswerMomentAsync(string userId, Guid matchId, MomentAnswerRequest request)
    {
        var session = RequireSession(matchId, userId);

        if (!session.TryAnswer(request.ToAnswer(), out var produced, out var error))
            throw new InvalidOperationException(error);

        var snapshot = session.Snapshot();
        await BroadcastAsync(matchId, "MomentSettled", snapshot);
        foreach (var e in produced)
            await BroadcastAsync(matchId, "MatchEvent", e);

        return snapshot;
    }

    public LiveStateDto SetShootoutOrder(string userId, Guid matchId, ShootoutOrderRequest request)
    {
        var session = RequireSession(matchId, userId);

        if (!session.TrySetShootoutOrder(request.PlayerIds ?? [], out var error))
            throw new InvalidOperationException(error);

        var snapshot = session.Snapshot();
        _ = BroadcastAsync(matchId, "StatusChanged", snapshot);
        return snapshot;
    }

    public async Task<LiveStateDto> FinishNowAsync(string userId, Guid matchId, CancellationToken ct = default)
    {
        var session = RequireSession(matchId, userId);

        // Stop the ticking loop first so it cannot persist the match twice.
        if (Loops.TryRemove(matchId, out var loop))
        {
            await loop.CancelAsync();
            loop.Dispose();
        }

        var produced = session.FastForward();
        var snapshot = session.Snapshot();

        await PersistAsync(session, ct);
        Sessions.TryRemove(matchId, out _);
        Owners.TryRemove(matchId, out _);

        foreach (var e in produced)
            await BroadcastAsync(matchId, "MatchEvent", e);

        await BroadcastAsync(matchId, "MatchFinished", snapshot);
        return snapshot;
    }

    private void StartLoop(LiveMatchSession session)
    {
        var cts = new CancellationTokenSource();
        Loops[session.MatchId] = cts;

        _ = Task.Run(async () =>
        {
            try
            {
                while (!cts.Token.IsCancellationRequested && session.Status != LiveMatchStatus.Finished)
                {
                    // Re-read the speed each tick so 1x/2x/4x switches apply at once.
                    // A decisive moment is watched more closely, so its ten
                    // seconds run out on time.
                    var wait = session.Status is LiveMatchStatus.Moment or LiveMatchStatus.PenaltyOrder
                        ? MomentPollMs
                        : BaseTickIntervalMs / (double)session.SpeedMultiplier;
                    await Task.Delay(TimeSpan.FromMilliseconds(wait), cts.Token);

                    if (session.Status == LiveMatchStatus.Finished)
                        break;

                    if (session.IsAbandoned(DateTime.UtcNow))
                        return;

                    if (session.Status == LiveMatchStatus.Paused)
                        continue;

                    // The manager has ten seconds; then the game plays it for him.
                    if (session.Status == LiveMatchStatus.Moment)
                    {
                        if (session.SettleMomentIfDue(DateTime.UtcNow, out var settled))
                        {
                            await BroadcastAsync(session.MatchId, "MomentSettled", session.Snapshot());
                            foreach (var e in settled)
                                await BroadcastAsync(session.MatchId, "MatchEvent", e);
                        }
                        continue;
                    }

                    // Twenty seconds to set the order of takers, then the suggested one.
                    if (session.Status == LiveMatchStatus.PenaltyOrder)
                    {
                        if (session.StartShootoutIfDue(DateTime.UtcNow))
                            await BroadcastAsync(session.MatchId, "StatusChanged", session.Snapshot());
                        continue;
                    }

                    // The page is still showing how the last moment came out.
                    if (session.IsHolding(DateTime.UtcNow))
                        continue;

                    if (session.Status == LiveMatchStatus.Finished)
                        break;

                    // The dressing room: wait for the manager's talk, then go
                    // on without one if it does not come.
                    if (session.Status == LiveMatchStatus.HalfTime)
                    {
                        if (session.ResumeAfterHalfTimeIfDue(DateTime.UtcNow))
                            await BroadcastAsync(session.MatchId, "StatusChanged", session.Snapshot());
                        continue;
                    }

                    var produced = session.Tick();
                    var snapshot = session.Snapshot();

                    await BroadcastAsync(session.MatchId, "Tick", snapshot);

                    foreach (var e in produced)
                        await BroadcastAsync(session.MatchId, "MatchEvent", e);

                    // A goal or a big chance gets time on screen before play goes on.
                    if (session.LastMinuteWasBig)
                        await Task.Delay(TimeSpan.FromMilliseconds(BigMomentPauseMs / (double)session.SpeedMultiplier), cts.Token);
                }

                if (session.Status == LiveMatchStatus.Finished)
                {
                    await PersistAsync(session, cts.Token);
                    await BroadcastAsync(session.MatchId, "MatchFinished", session.Snapshot());
                }
            }
            catch (OperationCanceledException)
            {
                // Shutdown or an explicit stop; nothing to report.
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Live match {MatchId} failed", session.MatchId);
            }
            finally
            {
                Sessions.TryRemove(session.MatchId, out _);
                Owners.TryRemove(session.MatchId, out _);
                Loops.TryRemove(session.MatchId, out _);
                cts.Dispose();
            }
        });
    }

    private async Task PersistAsync(LiveMatchSession session, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

        var match = await LoadMatchAsync(db, session.MatchId, ct);

        match.HomeGoals = session.HomeGoals;
        match.AwayGoals = session.AwayGoals;
        match.IsPlayed = true;
        // The manager's moments go with the match's numbers, for his season's record.
        match.StatisticsJson = MatchStatisticsStore.Write(
            session.Statistics is { } statistics && session.MomentTally is { } tally
                ? statistics with { Moments = tally }
                : session.Statistics);

        // A shoot-out played in front of the manager is the tie's, and the
        // cup does not take another after the round.
        if (session.ShootoutScore is { } shootout)
        {
            match.HomePenalties = shootout.Home;
            match.AwayPenalties = shootout.Away;
        }

        foreach (var e in session.Events)
        {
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

        SquadAftermath.Apply(match, session.Aftermath);

        // After the match's own aftermath, so its form is the one nudged.
        var squad = match.HomeTeamId == session.UserTeamId ? match.HomeTeam.Players : match.AwayTeam.Players;
        MomentAftermath.Apply(squad, session.MomentMarks);

        // A match the manager played out himself earns what any other does.
        SeasonService.PayResult(match);

        match.Tactics.Add(new TeamTactics
        {
            TeamId = session.UserTeamId,
            Minute = session.Minute,
            Formation = session.UserFormation,
            Style = session.UserStyle
        });

        var competition = await db.Competitions.FirstAsync(c => c.Id == session.CompetitionId, ct);

        // A knockout round is advanced by the cup service once both legs are in,
        // so only week-by-week competitions move their own clock here.
        var runsByWeek = competition.Kind == CompetitionKind.League
                         || competition.CurrentRound == CupRound.GroupStage;

        if (runsByWeek)
        {
            // A league counts rounds, and its rounds sit on season weeks.
            var currentWeek = competition.Kind == CompetitionKind.League
                ? LeagueCalendar.WeekOfRound(
                    await db.Matches.Where(m => m.CompetitionId == competition.Id)
                        .Select(m => m.WeekNumber).Distinct().ToListAsync(ct),
                    competition.CurrentWeek)
                : competition.CurrentWeek;

            var weekStillPending = await db.Matches
                .AnyAsync(m => m.CompetitionId == competition.Id
                            && m.WeekNumber == currentWeek
                            && !m.IsPlayed
                            && m.Id != match.Id, ct);

            if (!weekStillPending && match.WeekNumber == currentWeek)
                competition.CurrentWeek++;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// For the match that decides a cup tie, what its earlier legs left it at;
    /// null for any other match.
    /// </summary>
    private static async Task<TieDecider?> TieDeciderAsync(IAppDbContext db, Match match, CancellationToken ct)
    {
        if (match.TieId is not { } tieId)
            return null;

        var legs = await db.Matches
            .Where(m => m.TieId == tieId)
            .Select(m => new { m.Id, m.Leg, m.HomeTeamId, m.HomeGoals, m.AwayGoals, m.IsPlayed })
            .ToListAsync(ct);

        if ((match.Leg ?? 1) < legs.Max(l => l.Leg ?? 1))
            return null;

        var earlier = legs.Where(l => l.Id != match.Id && l.IsPlayed).ToList();
        return new TieDecider(
            earlier.Sum(l => l.HomeTeamId == match.HomeTeamId ? l.HomeGoals : l.AwayGoals),
            earlier.Sum(l => l.HomeTeamId == match.HomeTeamId ? l.AwayGoals : l.HomeGoals));
    }

    private static async Task<Match> LoadMatchAsync(IAppDbContext db, Guid matchId, CancellationToken ct) =>
        await db.Matches
            .Include(m => m.Competition)
            .Include(m => m.HomeTeam).ThenInclude(t => t.Players)
            .Include(m => m.AwayTeam).ThenInclude(t => t.Players)
            .Include(m => m.Events)
            .Include(m => m.Tactics)
            .FirstOrDefaultAsync(m => m.Id == matchId, ct)
        ?? throw new KeyNotFoundException("Matç tapılmadı.");

    /// <summary>The running match, if the caller is the manager who started it.
    /// Anyone else is told it is not running, so a match id alone gives nothing away.</summary>
    private static LiveMatchSession RequireSession(Guid matchId, string userId) =>
        Sessions.TryGetValue(matchId, out var session) && IsOwner(matchId, userId)
            ? session
            : throw new KeyNotFoundException("Bu matç hazırda canlı oynanılmır.");

    private Task BroadcastAsync(Guid matchId, string method, object payload) =>
        hub.Clients.Group(MatchHub.GroupFor(matchId)).SendAsync(method, payload);
}
