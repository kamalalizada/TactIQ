using TactIQ.Application.Seasons;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Live;

/// <summary>
/// In-memory state of a match being played out minute by minute. Only the
/// manager's own match runs this way; every other match is settled instantly.
/// </summary>
public class LiveMatchSession
{
    private readonly List<LiveEventDto> _events = [];
    private readonly Lock _gate = new();
    private readonly IMatchEngine _engine;
    private readonly MatchSide _home;
    private readonly MatchSide _away;

    public LiveMatchSession(
        Match match,
        Guid userTeamId,
        TacticalStyle style,
        string formation,
        int speedMultiplier,
        IMatchEngine engine)
    {
        MatchId = match.Id;
        CompetitionId = match.CompetitionId;
        SeasonId = match.Competition.SeasonId;
        UserTeamId = userTeamId;
        HomeTeam = match.HomeTeam;
        AwayTeam = match.AwayTeam;
        UserStyle = style;
        UserFormation = formation;
        SpeedMultiplier = Math.Clamp(speedMultiplier, 1, 4);

        _engine = engine;

        var userIsHome = HomeTeam.Id == userTeamId;
        _home = engine.CreateSide(HomeTeam, isHome: true, userIsHome ? style : TacticalStyle.Balanced);
        _away = engine.CreateSide(AwayTeam, isHome: false, userIsHome ? TacticalStyle.Balanced : style);

        // The other bench is run by the computer, the same manager every
        // match the player is not in has.
        var (user, opponent) = userIsHome ? (_home, _away) : (_away, _home);
        engine.HandToComputer(opponent, user);
    }

    public Guid MatchId { get; }
    public Guid CompetitionId { get; }

    /// <summary>The save file this match belongs to; the squad lives here.</summary>
    public Guid SeasonId { get; }
    public Guid UserTeamId { get; }

    public Team HomeTeam { get; }
    public Team AwayTeam { get; }

    public int Minute { get; private set; }
    public int HomeGoals => _home.Goals;
    public int AwayGoals => _away.Goals;
    public LiveMatchStatus Status { get; private set; } = LiveMatchStatus.Running;

    public TacticalStyle UserStyle { get; private set; }
    public string UserFormation { get; private set; }
    public int SubstitutionsUsed => UserSide.SubstitutionsUsed;

    /// <summary>The match's numbers, set at the final whistle.</summary>
    public MatchStatistics? Statistics { get; private set; }

    private static readonly TimeSpan AbandonedAfter = TimeSpan.FromMinutes(10);
    private DateTime _pausedAt;

    public int SpeedMultiplier { get; private set; }

    public bool UserIsHome => HomeTeam.Id == UserTeamId;
    public Team UserTeam => UserIsHome ? HomeTeam : AwayTeam;
    public Team OpponentTeam => UserIsHome ? AwayTeam : HomeTeam;

    private MatchSide UserSide => UserIsHome ? _home : _away;

    /// <summary>Condition, cards and injuries both sides finished with.</summary>
    public IReadOnlyList<PlayerAftermath> Aftermath =>
        _engine.Aftermath(_home).Concat(_engine.Aftermath(_away)).ToList();

    public IReadOnlyList<LiveEventDto> Events
    {
        get { lock (_gate) return _events.ToList(); }
    }

    public void ApplyStyle(TacticalStyle style)
    {
        lock (_gate)
        {
            UserStyle = style;
            UserSide.Style = style;
        }
    }

    /// <summary>Changes the managed side's instructions for the rest of this match.</summary>
    public void ApplyInstructions(TeamInstructionsDto instructions)
    {
        lock (_gate)
        {
            var updated = UserSide.Instructions.Copy();
            instructions.ApplyTo(updated);
            UserSide.Instructions = updated;
        }
    }

    public void ApplyFormation(string formation)
    {
        lock (_gate) UserFormation = formation;
    }

    public void ApplySpeed(int speedMultiplier)
    {
        lock (_gate) SpeedMultiplier = Math.Clamp(speedMultiplier, 1, 4);
    }

    /// <summary>
    /// Plays out every remaining minute at once, so the manager can skip to the
    /// final whistle. Returns the events those minutes produced.
    /// </summary>
    public IReadOnlyList<LiveEventDto> FastForward()
    {
        var produced = new List<LiveEventDto>();

        lock (_gate)
        {
            if (Status == LiveMatchStatus.Finished)
                return produced;

            // Resume first: a paused match would otherwise refuse to tick.
            Status = LiveMatchStatus.Running;
        }

        while (Status != LiveMatchStatus.Finished)
        {
            // Skipping to the end skips the dressing room too.
            lock (_gate)
                if (Status == LiveMatchStatus.HalfTime)
                    Status = LiveMatchStatus.Running;

            produced.AddRange(Tick());
        }

        return produced;
    }

    /// <summary>How long the dressing room waits for the manager at 1x before play goes on without a word.</summary>
    public static readonly TimeSpan HalfTimeWait = TimeSpan.FromSeconds(15);

    private DateTime _halfTimeAt;
    private TalkTone? _talk;
    private int? _talkPercent;

    /// <summary>The manager's half-time talk. Only while the match stands at half-time.</summary>
    public bool TryTalk(TalkTone tone, out string error)
    {
        lock (_gate)
        {
            if (Status != LiveMatchStatus.HalfTime)
            {
                error = "Komanda ilə yalnız fasilədə danışmaq olar.";
                return false;
            }

            var side = UserSide;
            var opponent = UserIsHome ? _away : _home;
            _talkPercent = Simulation.HalfTimeTalk.Give(side, tone, side.Goals, opponent.Goals);
            _talk = tone;
            Status = LiveMatchStatus.Running;
            error = "";
            return true;
        }
    }

    /// <summary>
    /// Whether the dressing room has waited long enough, and if so sends the
    /// side out without a talk. Waits less at a higher speed.
    /// </summary>
    public bool ResumeAfterHalfTimeIfDue(DateTime now)
    {
        lock (_gate)
        {
            if (Status != LiveMatchStatus.HalfTime
                || now - _halfTimeAt < HalfTimeWait / SpeedMultiplier)
                return false;

            Status = LiveMatchStatus.Running;
            return true;
        }
    }

    public bool TrySubstitute(Guid playerOutId, Guid playerInId, out string error)
    {
        lock (_gate)
        {
            var side = UserSide;
            var outgoing = side.Players.FirstOrDefault(p => p.Id == playerOutId);
            var incoming = side.Players.FirstOrDefault(p => p.Id == playerInId);

            if (outgoing is null || incoming is null)
            {
                error = "Hər iki oyunçu sizin komandanızdan olmalıdır.";
                return false;
            }

            // Only the live side changes: the saved line-up is the manager's
            // standing selection and must survive a substitution made during a
            // single match.
            if (!side.TrySubstitute(outgoing, incoming, Minute, out error))
                return false;

            _events.Add(new LiveEventDto(
                Minute,
                MatchEventType.Substitution,
                side.Team.Id,
                Commentary.SubstitutionLine(incoming, outgoing, side.Team.Name),
                incoming.Id));

            return true;
        }
    }

    /// <summary>Advances one simulated minute and returns whatever it produced.</summary>
    public IReadOnlyList<LiveEventDto> Tick()
    {
        lock (_gate)
        {
            if (Status != LiveMatchStatus.Running)
                return [];

            Minute++;

            var moments = new List<PlayMoment>();
            var produced = _engine.PlayMinute(_home, _away, Minute, moments)
                .Select(e => new LiveEventDto(e.Minute, e.EventType, e.TeamId, e.Description, e.PlayerId, e.AssistPlayerId))
                .ToList();

            _events.AddRange(produced);
            _moments = moments;

            if (Minute >= EngineConstants.RegularTimeMinutes)
            {
                Status = LiveMatchStatus.Finished;
                Statistics = _engine.FinalWhistle(_home, _away);
            }
            else if (Minute == HalfTimeTalk.Minute)
            {
                Status = LiveMatchStatus.HalfTime;
                _halfTimeAt = DateTime.UtcNow;
            }

            return produced;
        }
    }

    public void Pause()
    {
        lock (_gate)
        {
            if (Status == LiveMatchStatus.Running)
            {
                Status = LiveMatchStatus.Paused;
                _pausedAt = DateTime.UtcNow;
            }
        }
    }

    public void Resume()
    {
        lock (_gate)
        {
            if (Status == LiveMatchStatus.Paused)
                Status = LiveMatchStatus.Running;
        }
    }

    /// <summary>
    /// A running match ends by itself, but a paused one would wait for ever,
    /// holding one of the few live slots after its manager has left.
    /// </summary>
    public bool IsAbandoned(DateTime now)
    {
        lock (_gate)
            return Status == LiveMatchStatus.Paused && now - _pausedAt >= AbandonedAfter;
    }

    private IReadOnlyList<PlayMoment> _moments = [];

    /// <summary>xG from which a chance is worth stopping the clock for.</summary>
    public const double BigChanceXg = 0.3;

    /// <summary>
    /// Whether the minute just played held something worth a pause to watch:
    /// a goal, a penalty or a big chance.
    /// </summary>
    public bool LastMinuteWasBig
    {
        get
        {
            lock (_gate)
            {
                return _moments.SelectMany(m => m.Steps).Any(s =>
                    s.Kind is PlayStepKind.Penalty or PlayStepKind.OwnGoal
                    || s.Outcome == ShotOutcome.Goal
                    || (s.Kind == PlayStepKind.Shot && s.Xg >= BigChanceXg));
            }
        }
    }

    private static List<PitchPlayerDto> Pitch(MatchSide side) =>
        side.OnPitch.Select(p => new PitchPlayerDto(p.Id, p.Name, p.ShirtNumber, p.PlayedRole)).ToList();

    public LiveStateDto Snapshot()
    {
        lock (_gate)
        {
            return new LiveStateDto(
                MatchId,
                SeasonId,
                CompetitionId,
                Minute,
                Status,
                HomeTeam.Id,
                HomeTeam.Name,
                HomeGoals,
                AwayTeam.Id,
                AwayTeam.Name,
                AwayGoals,
                UserStyle,
                UserFormation,
                SubstitutionsUsed,
                SquadRules.MaxSubstitutions - SubstitutionsUsed,
                SpeedMultiplier,
                UserSide.Players
                    .Select(p => new LivePlayerDto(
                        p.Id,
                        p.Name,
                        p.Position,
                        p.NaturalRole,
                        p.PlayedRole,
                        p.ShirtNumber,
                        p.Overall,
                        (int)Math.Round(p.Stamina),
                        p.OnPitch,
                        p.SentOff,
                        p.Injured,
                        p.YellowCards,
                        p.SubbedOff,
                        p.Source.Form,
                        p.Source.Morale))
                    .ToList(),
                _events.ToList(),
                _home.Stats,
                _away.Stats,
                LaneShares.All.Select(lane => new LaneDuelDto(
                    lane,
                    Math.Round(AttackResolver.Pressure(_home, _away, lane) * 100),
                    Math.Round(AttackResolver.Pressure(_away, _home, lane) * 100)))
                    .ToList(),
                Pitch(_home),
                Pitch(_away),
                _moments,
                TeamInstructionsDto.From(UserSide.Instructions),
                Status == LiveMatchStatus.HalfTime
                    ? Enum.GetValues<TalkTone>()
                        .Select(t => new TalkOptionDto(t, Simulation.HalfTimeTalk.Label(t), Simulation.HalfTimeTalk.Hint(t)))
                        .ToList()
                    : [],
                _talk,
                _talkPercent,
                HomeTeam.LogoUrl,
                AwayTeam.LogoUrl);
        }
    }
}
