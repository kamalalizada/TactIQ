using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>One kick of a shoot-out, as the page lists it.</summary>
public sealed record ShootoutKickDto(int Round, Guid TeamId, Guid PlayerId, string PlayerName, ShotOutcome Outcome);

/// <summary>A man the manager can put in his order of takers.</summary>
public sealed record ShootoutTakerDto(Guid PlayerId, string Name, int ShirtNumber, PlayerRole Role, int Shooting);

/// <summary>The shoot-out as it stands.</summary>
public sealed record ShootoutDto(
    int HomeScore,
    int AwayScore,
    IReadOnlyList<ShootoutKickDto> Kicks,
    IReadOnlyList<ShootoutTakerDto> Order,
    bool ChoosingOrder,
    double? OrderSecondsLeft,
    bool Over,
    Guid? WinnerId);

/// <summary>
/// A shoot-out in the manager's live match (docs/decisions.md, Q33). The home
/// side kicks first; five each, then sudden death. He takes every one of his
/// side's kicks and keeps goal for every one of theirs, each as a decisive
/// moment. His order of takers is his to set; the other side goes by its
/// penalty taker and then its best finishers. Everyone on the pitch kicks once
/// before anyone kicks twice.
/// </summary>
public sealed class Shootout
{
    /// <summary>Kicks each before sudden death.</summary>
    public const int Regulation = 5;

    /// <summary>Rounds of sudden death before the tie is given to the side that kicked first.</summary>
    public const int MaxSuddenDeath = 20;

    /// <summary>How long the manager has to set his order of takers.</summary>
    public static readonly TimeSpan OrderWait = TimeSpan.FromSeconds(20);

    private readonly MatchSide _home;
    private readonly MatchSide _away;
    private readonly bool _userIsHome;
    private readonly List<ShootoutKickDto> _kicks = [];
    private List<MatchPlayer> _homeOrder;
    private List<MatchPlayer> _awayOrder;
    private Kick? _pending;

    public Shootout(MatchSide home, MatchSide away, bool userIsHome)
    {
        _home = home;
        _away = away;
        _userIsHome = userIsHome;
        _homeOrder = SuggestedOrder(home);
        _awayOrder = SuggestedOrder(away);
    }

    public int HomeScore { get; private set; }
    public int AwayScore { get; private set; }
    public bool HasPending => _pending is not null;

    private int HomeTaken => _kicks.Count(k => k.TeamId == _home.Team.Id);
    private int AwayTaken => _kicks.Count(k => k.TeamId == _away.Team.Id);

    private MatchSide UserSide => _userIsHome ? _home : _away;
    private List<MatchPlayer> UserOrder => _userIsHome ? _homeOrder : _awayOrder;

    /// <summary>
    /// Who kicks, in turn: the named penalty taker, then the outfield by their
    /// finishing, the keeper last.
    /// </summary>
    public static List<MatchPlayer> SuggestedOrder(MatchSide side)
    {
        var onPitch = side.OnPitch.ToList();
        var taker = AttackResolver.PenaltyTaker(side);

        return onPitch
            .OrderBy(p => p == taker ? 0 : p.Position == Position.GK ? 2 : 1)
            .ThenByDescending(p => p.Shooting)
            .ToList();
    }

    /// <summary>
    /// The manager's order. Those he names kick first, in his order; anyone on
    /// the pitch he left out follows in the suggested order.
    /// </summary>
    public bool TrySetOrder(IReadOnlyList<Guid> playerIds, out string error)
    {
        if (_kicks.Count > 0 || _pending is not null)
        {
            error = "Penalti seriyası artıq başlayıb.";
            return false;
        }

        if (playerIds.Distinct().Count() != playerIds.Count)
        {
            error = "Bir oyunçu sırada iki dəfə ola bilməz.";
            return false;
        }

        var suggested = SuggestedOrder(UserSide);
        var chosen = new List<MatchPlayer>();
        foreach (var id in playerIds)
        {
            var player = suggested.FirstOrDefault(p => p.Id == id);
            if (player is null)
            {
                error = "Penaltini yalnız meydandakı oyunçu vura bilər.";
                return false;
            }
            chosen.Add(player);
        }

        var order = chosen.Concat(suggested.Where(p => !chosen.Contains(p))).ToList();
        if (_userIsHome)
            _homeOrder = order;
        else
            _awayOrder = order;

        error = "";
        return true;
    }

    /// <summary>Whether the shoot-out is settled: one side can no longer catch the other.</summary>
    public bool IsOver
    {
        get
        {
            int home = HomeTaken, away = AwayTaken;

            if (home <= Regulation && away <= Regulation)
            {
                return HomeScore + (Regulation - home) < AwayScore
                    || AwayScore + (Regulation - away) < HomeScore;
            }

            return home == away && (HomeScore != AwayScore || home >= Regulation + MaxSuddenDeath);
        }
    }

    public Guid? WinnerId =>
        !IsOver ? null
        : HomeScore > AwayScore ? _home.Team.Id
        : AwayScore > HomeScore ? _away.Team.Id
        : _home.Team.Id;

    /// <summary>The next kick, set up and waiting for the manager.</summary>
    public MomentView NextKick(int minute)
    {
        if (IsOver)
            throw new InvalidOperationException("Penalti seriyası bitib.");

        if (_pending is null)
        {
            var homeKicks = HomeTaken == AwayTaken;
            var (kicking, keeping, order, taken) = homeKicks
                ? (_home, _away, _homeOrder, HomeTaken)
                : (_away, _home, _awayOrder, AwayTaken);

            var taker = order[taken % order.Count];
            var keeper = keeping.Keeper;
            _pending = new Kick(
                Guid.NewGuid(),
                kicking == UserSide ? MomentKind.ShootoutKick : MomentKind.ShootoutSave,
                minute,
                kicking,
                taker,
                keeper,
                AttackResolver.PenaltyChance(taker, keeper),
                taken + 1);
        }

        return _pending.View();
    }

    /// <summary>
    /// Takes the waiting kick with the manager's answer: his strike on his own
    /// kicks, his dive on theirs. With no answer it goes as the engine would.
    /// </summary>
    public MomentResult Settle(MomentAnswer? answer, MomentPolicy? policy, Random random)
    {
        var kick = _pending ?? throw new InvalidOperationException("Gözləyən penalti yoxdur.");
        _pending = null;

        ShotOutcome outcome;
        double x, y;
        DiveZone dive;
        bool answered;

        if (kick.Kind == MomentKind.ShootoutSave)
        {
            answered = answer?.Dive is not null;
            var (saved, aim) = MomentRules.Save(kick.Taker.Shooting, kick.Keeper?.Goalkeeping ?? 30, answer?.Dive, random);
            outcome = kick.Keeper is null && saved == ShotOutcome.Saved ? ShotOutcome.Goal : saved;
            (x, y) = outcome == ShotOutcome.Wide ? MomentRules.WidePoint(random) : MomentRules.PointIn(aim, random);
            dive = answer?.Dive ?? (outcome == ShotOutcome.Saved ? aim : (DiveZone)random.Next(5));

            if (policy is not null)
            {
                policy.Faced++;
                if (outcome != ShotOutcome.Goal)
                    policy.Saved++;
            }
        }
        else
        {
            answered = answer?.Power is not null;
            if (answered)
                (outcome, x, y) = MomentRules.Strike(kick.Chance, kick.Taker.Shooting, answer!, random);
            else
            {
                outcome = MomentRules.UnplayedPenalty(kick.Chance, kick.Keeper is not null, random);
                (x, y) = outcome switch
                {
                    ShotOutcome.Goal => MomentRules.PointIn(random.NextDouble() < 0.5 ? DiveZone.BottomLeft : DiveZone.TopRight, random),
                    ShotOutcome.Saved => MomentRules.PointIn(DiveZone.Middle, random),
                    _ => MomentRules.WidePoint(random)
                };
            }

            dive = MomentRules.KeeperDiveFor(outcome, x, y, random);

            if (policy is not null)
            {
                policy.Taken++;
                if (outcome == ShotOutcome.Goal)
                    policy.Scored++;
            }
        }

        if (outcome == ShotOutcome.Goal)
        {
            if (kick.Kicking == _home)
                HomeScore++;
            else
                AwayScore++;
        }

        _kicks.Add(new ShootoutKickDto(kick.Round, kick.Kicking.Team.Id, kick.Taker.Id, kick.Taker.Name, outcome));

        // A shoot-out level after every round of sudden death allowed goes to
        // the side that kicked first, as an unplayed one does.
        if (IsOver && HomeScore == AwayScore)
            HomeScore++;

        return new MomentResult(kick.Id, kick.Kind, outcome, Math.Round(x, 3), Math.Round(y, 3), dive, answered,
            kick.Taker.Id, kick.Taker.Name);
    }

    /// <summary>Plays out every kick left as the engine would, for a manager who skipped to the end.</summary>
    public void PlayOut(int minute, MomentPolicy? policy, Random random)
    {
        while (!IsOver)
        {
            NextKick(minute);
            Settle(null, policy, random);
        }
    }

    public ShootoutDto Snapshot(bool choosingOrder, double? orderSecondsLeft) => new(
        HomeScore,
        AwayScore,
        _kicks.ToList(),
        UserOrder.Select(p => new ShootoutTakerDto(p.Id, p.Name, p.ShirtNumber, p.PlayedRole, p.Shooting)).ToList(),
        choosingOrder,
        orderSecondsLeft,
        IsOver,
        WinnerId);

    private sealed record Kick(
        Guid Id,
        MomentKind Kind,
        int Minute,
        MatchSide Kicking,
        MatchPlayer Taker,
        MatchPlayer? Keeper,
        double Chance,
        int Round)
    {
        public MomentView View() => new(
            Id,
            Kind,
            Minute,
            Taker.Id,
            Taker.Name,
            Taker.ShirtNumber,
            Keeper?.Id,
            Keeper?.Name,
            Math.Round(Chance, 2),
            MomentRules.PowerTarget,
            Math.Round(MomentRules.PowerZone(Taker.Shooting), 3),
            MomentRules.SecondsToAnswer);
    }
}
