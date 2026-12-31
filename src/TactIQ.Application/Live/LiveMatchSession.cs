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
    private readonly TieDecider? _tie;
    private readonly Random _random;
    private Shootout? _shootout;

    public LiveMatchSession(
        Match match,
        Guid userTeamId,
        TacticalStyle style,
        string formation,
        int speedMultiplier,
        IMatchEngine engine,
        bool decisiveMoments = false,
        TieDecider? tie = null,
        Random? random = null)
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

        if (decisiveMoments)
            user.Moments = new MomentPolicy();

        _tie = tie;
        _random = random ?? Random.Shared;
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
            // Skipping to the end skips the dressing room too, and leaves the
            // decisive moments to the engine.
            lock (_gate)
                if (Status is LiveMatchStatus.HalfTime or LiveMatchStatus.PenaltyOrder)
                    Status = LiveMatchStatus.Running;

            if (Status == LiveMatchStatus.Moment)
                produced.AddRange(SettleMoment(null));
            else
                produced.AddRange(Tick());
        }

        return produced;
    }

    private MomentView? _moment;
    private DateTime _momentDeadline;
    private TimeSpan _momentLeftWhenPaused;
    private LiveMatchStatus _pausedFrom = LiveMatchStatus.Running;
    private MomentResult? _lastMoment;
    private DateTime _holdUntil;

    /// <summary>How long play waits after a moment, for the page to show how it came out.</summary>
    public static readonly TimeSpan AfterMomentHold = TimeSpan.FromSeconds(3.5);

    private MomentPolicy? Policy => UserSide.Moments;

    /// <summary>The manager's answer to the moment the match stands at.</summary>
    public bool TryAnswer(MomentAnswer answer, out IReadOnlyList<LiveEventDto> produced, out string error)
    {
        lock (_gate)
        {
            produced = [];
            if (Status != LiveMatchStatus.Moment || _moment is null)
            {
                error = "Hazırda həlledici an yoxdur.";
                return false;
            }

            produced = SettleMoment(answer);
            error = "";
            return true;
        }
    }

    /// <summary>Whether the moment has waited its ten seconds, and if so lets the game play it.</summary>
    public bool SettleMomentIfDue(DateTime now, out IReadOnlyList<LiveEventDto> produced)
    {
        lock (_gate)
        {
            produced = [];
            if (Status != LiveMatchStatus.Moment || now < _momentDeadline)
                return false;

            produced = SettleMoment(null);
            return true;
        }
    }

    /// <summary>Whether play is still holding on the last moment's outcome.</summary>
    public bool IsHolding(DateTime now)
    {
        lock (_gate) return now < _holdUntil;
    }

    private IReadOnlyList<LiveEventDto> SettleMoment(MomentAnswer? answer)
    {
        lock (_gate)
        {
            if (_shootout is { HasPending: true } shootout)
            {
                _lastMoment = shootout.Settle(answer, Policy, _random);
                Mark(_moment, _lastMoment);
                _moment = null;
                _holdUntil = DateTime.UtcNow + AfterMomentHold;
                Status = shootout.IsOver ? LiveMatchStatus.Finished : LiveMatchStatus.Running;
                return [];
            }

            var moments = new List<PlayMoment>();
            var settled = _engine.Settle(_home, _away, answer, moments);

            var produced = settled.Events
                .Select(e => new LiveEventDto(e.Minute, e.EventType, e.TeamId, e.Description, e.PlayerId, e.AssistPlayerId))
                .ToList();

            _events.AddRange(produced);
            _moments = moments;
            Mark(_moment, settled.Result);
            _moment = null;
            _lastMoment = settled.Result;
            _holdUntil = DateTime.UtcNow + AfterMomentHold;

            Status = LiveMatchStatus.Running;
            AfterMinute();
            return produced;
        }
    }

    private readonly List<MomentMark> _marks = [];

    /// <summary>Who each moment the manager played touched, for the squad after the match.</summary>
    public IReadOnlyList<MomentMark> MomentMarks
    {
        get { lock (_gate) return _marks.ToList(); }
    }

    /// <summary>The manager's moments in this match, for its record; null when they were off.</summary>
    public MomentTally? MomentTally
    {
        get
        {
            lock (_gate)
                return Policy is { } p ? new MomentTally(UserTeamId, p.Taken, p.Scored, p.Faced, p.Saved) : null;
        }
    }

    private void Mark(MomentView? view, MomentResult result)
    {
        if (view is null || !result.Answered)
            return;

        var keeping = view.Kind is MomentKind.PenaltyAgainst or MomentKind.ShootoutSave;
        var playerId = keeping ? view.KeeperId : view.ShooterId;
        if (playerId is { } id)
            _marks.Add(new MomentMark(id, keeping ? result.Outcome != ShotOutcome.Goal : result.Outcome == ShotOutcome.Goal));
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

            // Past ninety minutes the only thing left to play is the next kick.
            if (_shootout is not null)
            {
                _moments = [];
                _moment = _shootout.NextKick(Minute);
                _momentDeadline = DateTime.UtcNow + TimeSpan.FromSeconds(MomentRules.SecondsToAnswer);
                Status = LiveMatchStatus.Moment;
                return [];
            }

            Minute++;

            var moments = new List<PlayMoment>();
            var produced = _engine.PlayMinute(_home, _away, Minute, moments)
                .Select(e => new LiveEventDto(e.Minute, e.EventType, e.TeamId, e.Description, e.PlayerId, e.AssistPlayerId))
                .ToList();

            _events.AddRange(produced);
            _moments = moments;

            // A decisive moment holds the minute open until the manager plays it.
            if (_engine.Waiting(_home, _away) is { } moment)
            {
                _moment = moment;
                _momentDeadline = DateTime.UtcNow + TimeSpan.FromSeconds(MomentRules.SecondsToAnswer);
                Status = LiveMatchStatus.Moment;
                return produced;
            }

            AfterMinute();
            return produced;
        }
    }

    /// <summary>The whistle at the end of a minute: half-time or full time.</summary>
    private void AfterMinute()
    {
        if (Minute >= EngineConstants.RegularTimeMinutes)
        {
            Statistics = _engine.FinalWhistle(_home, _away);

            // A tie level after its deciding match goes to penalties here, in
            // front of the manager, when he plays the moments; otherwise the
            // cup takes them after the round as before.
            if (NeedsShootout())
            {
                _shootout = new Shootout(_home, _away, UserIsHome);
                Policy!.InShootout = true;
                _momentDeadline = DateTime.UtcNow + Shootout.OrderWait;
                Status = LiveMatchStatus.PenaltyOrder;
            }
            else
                Status = LiveMatchStatus.Finished;
        }
        else if (Minute == HalfTimeTalk.Minute)
        {
            Status = LiveMatchStatus.HalfTime;
            _halfTimeAt = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Whether the final whistle leaves a tie level that this match decides,
    /// with the manager playing the moments.
    /// </summary>
    private bool NeedsShootout() =>
        _tie is { } tie
        && Policy is not null
        && tie.HomeEarlier + _home.Goals == tie.AwayEarlier + _away.Goals;

    /// <summary>The shoot-out's score, once there has been one: for the match's record.</summary>
    public (int Home, int Away)? ShootoutScore
    {
        get
        {
            lock (_gate)
                return _shootout is { IsOver: true } s ? (s.HomeScore, s.AwayScore) : null;
        }
    }

    /// <summary>The manager's order of penalty takers, while he is still choosing it.</summary>
    public bool TrySetShootoutOrder(IReadOnlyList<Guid> playerIds, out string error)
    {
        lock (_gate)
        {
            if (_shootout is null || Status is not (LiveMatchStatus.PenaltyOrder or LiveMatchStatus.Paused)
                || (Status == LiveMatchStatus.Paused && _pausedFrom != LiveMatchStatus.PenaltyOrder))
            {
                error = "Penalti vuranlarının sırası yalnız seriyadan əvvəl seçilir.";
                return false;
            }

            if (!_shootout.TrySetOrder(playerIds, out error))
                return false;

            // Set while paused, the kicks start when he resumes.
            if (Status == LiveMatchStatus.Paused)
                _pausedFrom = LiveMatchStatus.Running;
            else
                Status = LiveMatchStatus.Running;
            return true;
        }
    }

    /// <summary>Whether the twenty seconds for the order have gone, and if so starts with the suggested one.</summary>
    public bool StartShootoutIfDue(DateTime now)
    {
        lock (_gate)
        {
            if (Status != LiveMatchStatus.PenaltyOrder || now < _momentDeadline)
                return false;

            Status = LiveMatchStatus.Running;
            return true;
        }
    }

    /// <summary>
    /// Stops play. At a decisive moment the clock on it stops too, and picks up
    /// where it left off.
    /// </summary>
    public void Pause()
    {
        lock (_gate)
        {
            if (Status is LiveMatchStatus.Running or LiveMatchStatus.Moment or LiveMatchStatus.PenaltyOrder)
            {
                if (Status is LiveMatchStatus.Moment or LiveMatchStatus.PenaltyOrder)
                    _momentLeftWhenPaused = _momentDeadline - DateTime.UtcNow;

                _pausedFrom = Status;
                Status = LiveMatchStatus.Paused;
                _pausedAt = DateTime.UtcNow;
            }
        }
    }

    public void Resume()
    {
        lock (_gate)
        {
            if (Status != LiveMatchStatus.Paused)
                return;

            Status = _pausedFrom;
            if (Status is LiveMatchStatus.Moment or LiveMatchStatus.PenaltyOrder)
                _momentDeadline = DateTime.UtcNow + _momentLeftWhenPaused;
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
                AwayTeam.LogoUrl,
                _moment,
                _moment is null ? null : SecondsLeft(),
                _lastMoment,
                Policy is not null,
                Policy?.Taken ?? 0,
                Policy?.Scored ?? 0,
                Policy?.Faced ?? 0,
                Policy?.Saved ?? 0,
                _shootout?.Snapshot(ChoosingOrder, ChoosingOrder ? SecondsLeft() : null));
        }
    }

    private bool ChoosingOrder =>
        Status == LiveMatchStatus.PenaltyOrder
        || (Status == LiveMatchStatus.Paused && _pausedFrom == LiveMatchStatus.PenaltyOrder);

    /// <summary>Seconds left on the clock the match stands at; still while paused.</summary>
    private double SecondsLeft() =>
        Math.Max(0, Math.Round((Status == LiveMatchStatus.Paused
            ? _momentLeftWhenPaused
            : _momentDeadline - DateTime.UtcNow).TotalSeconds, 1));
}
