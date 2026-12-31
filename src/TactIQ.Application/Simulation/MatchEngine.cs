using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

public class MatchEngine : IMatchEngine
{
    private readonly Random _random;
    private readonly AttackResolver _attacks;
    private readonly Commentary _say;

    /// <summary>Events a match settled at once does not keep: every shot is
    /// already counted in its statistics, and storing each one for thousands
    /// of matches a season would fill the database with lines nobody reads.</summary>
    private static readonly HashSet<MatchEventType> MinorEvents = [MatchEventType.Save, MatchEventType.ShotOffTarget];

    /// <summary>Average chance that a shot goes in, for quick previews.</summary>
    private const double AverageShotConversion = 0.11;

    public MatchEngine(Random? random = null)
    {
        _random = random ?? Random.Shared;
        _say = new Commentary(_random);
        _attacks = new AttackResolver(_random, _say);
    }

    public MatchSimulationResult SimulateInstant(Team home, Team away, Guid? managedTeamId = null)
    {
        var homeSide = CreateSide(home, isHome: true, TacticalStyle.Balanced);
        var awaySide = CreateSide(away, isHome: false, TacticalStyle.Balanced);

        Prepare(homeSide, awaySide, managedTeamId);
        Prepare(awaySide, homeSide, managedTeamId);

        var events = new List<SimulatedEvent>();

        for (var minute = 1; minute <= EngineConstants.RegularTimeMinutes; minute++)
            events.AddRange(PlayMinute(homeSide, awaySide, minute));

        var statistics = FinalWhistle(homeSide, awaySide);

        return new MatchSimulationResult(
            homeSide.Goals,
            awaySide.Goals,
            events.Where(e => !MinorEvents.Contains(e.EventType)).ToList(),
            Aftermath(homeSide).Concat(Aftermath(awaySide)).ToList(),
            statistics);
    }

    /// <summary>Builds the live view of a team, picking a fit eleven and rolling
    /// the day's form.</summary>
    public MatchSide CreateSide(Team team, bool isHome, TacticalStyle style)
    {
        var side = new MatchSide(team, isHome, style, RandomForm());
        EnsureValidEleven(side);
        return side;
    }

    /// <summary>
    /// A side as it would line up today, with no match-day form: the eleven
    /// the engine would field, the unavailable replaced as at kick-off. Used
    /// to read the opponent's plan before the match.
    /// </summary>
    public static MatchSide PreviewSide(Team team, bool isHome)
    {
        var side = new MatchSide(team, isHome, TacticalStyle.Balanced, 0);
        EnsureValidEleven(side);
        return side;
    }

    /// <summary>The manager's own side keeps his plan, with an assistant on
    /// the bench for the changes the match forces; any other goes to the computer.</summary>
    private void Prepare(MatchSide side, MatchSide opponent, Guid? managedTeamId)
    {
        if (managedTeamId is { } id && side.Team.Id == id)
            side.Manager = AiManager.Assistant(_random, side);
        else
            HandToComputer(side, opponent);
    }

    public void HandToComputer(MatchSide side, MatchSide opponent)
    {
        side.Manager = new AiManager(_random);
        side.Manager.PrepareMatch(side, opponent);
    }

    public MatchStatistics FinalWhistle(MatchSide home, MatchSide away)
    {
        var statistics = PlayerRating.Finish(home, away);

        foreach (var line in new[] { statistics.Home, statistics.Away })
            line.Xg = Math.Round(line.Xg, 2);
        foreach (var line in statistics.Players)
            line.Xg = Math.Round(line.Xg, 2);

        return statistics;
    }

    /// <summary>Scales a FIFA-style 50-100 rating into an exponentially weighted score.</summary>
    internal static double Scale(double rating) => Math.Pow(Math.Max(1.0, rating - 45.0), 2.5);

    /// <summary>Runs one minute for both sides and returns whatever happened.</summary>
    /// <param name="moments">When given, every attacking move of the minute is
    /// added to it step by step, for a live match to draw. Recording draws no
    /// random numbers, so the minute plays out the same either way.</param>
    public IReadOnlyList<SimulatedEvent> PlayMinute(MatchSide home, MatchSide away, int minute, List<PlayMoment>? moments = null)
    {
        var events = new List<SimulatedEvent>();

        if (minute == 1)
        {
            home.KickOff();
            away.KickOff();
        }

        // The benches move first: an injury from last minute is dealt with now.
        events.AddRange(ManagerActs(home, away, minute));
        events.AddRange(ManagerActs(away, home, minute));

        home.TickMinute(EngineConstants.StaminaPerMinute);
        away.TickMinute(EngineConstants.StaminaPerMinute);

        // Tired legs give way without anyone near them; the bench deals with
        // it next minute, as with any other injury.
        events.AddRange(Strains(home, minute));
        events.AddRange(Strains(away, minute));

        // Who has the ball this minute. The better passing side keeps it more.
        var homeWeight = Math.Pow(home.Possession, EngineConstants.PossessionExponent);
        var awayWeight = Math.Pow(away.Possession, EngineConstants.PossessionExponent);
        var homeShare = homeWeight / (homeWeight + awayWeight);

        home.RecordPossession(homeShare);
        away.RecordPossession(1 - homeShare);

        // Two chances a minute for an attack to start, so a busy minute can hold two.
        // A side playing at a higher tempo turns its time on the ball into more
        // attacks; at Normal on both sides this is the plain rate and share.
        var homeRate = homeShare * home.AttackRate;
        var awayRate = (1 - homeShare) * away.AttackRate;
        var attackChance = EngineConstants.BaseAttacksPerMatch / (2.0 * EngineConstants.RegularTimeMinutes)
            * (homeRate + awayRate);
        var homeAttackShare = homeRate / (homeRate + awayRate);

        for (var i = 0; i < 2; i++)
        {
            if (_random.NextDouble() >= attackChance)
                continue;

            var homeHasBall = _random.NextDouble() < homeAttackShare;
            var (attacking, defending) = homeHasBall ? (home, away) : (away, home);

            events.AddRange(ToEvents(_attacks.Resolve(attacking, defending, minute, moments), minute));

            // A decisive moment ends the minute where it stopped: the rest of it
            // waits on the manager.
            if (Waiting(home, away) is not null)
                break;
        }

        return events;
    }

    private static IEnumerable<SimulatedEvent> ToEvents(IEnumerable<AttackOutcome> outcomes, int minute) =>
        outcomes.Select(outcome => new SimulatedEvent(
            minute,
            outcome.Type,
            outcome.Owner.Team.Id,
            outcome.Player?.Id,
            outcome.Assist?.Id,
            outcome.Description));

    public MomentView? Waiting(MatchSide home, MatchSide away) =>
        (home.Moments?.Pending ?? away.Moments?.Pending)?.View();

    public MomentSettled Settle(MatchSide home, MatchSide away, MomentAnswer? answer, List<PlayMoment>? moments = null)
    {
        var pending = home.Moments?.Pending ?? away.Moments?.Pending
                      ?? throw new InvalidOperationException("Gözləyən həlledici an yoxdur.");

        var (outcomes, result) = _attacks.Conclude(pending, answer);

        // The move the page is drawing ends with the strike, and whatever
        // followed from it: a corner after a save, say.
        if (moments is not null && pending.Move.Steps is { } steps)
            moments.Add(new PlayMoment(pending.Minute, pending.Attacking.Team.Id, pending.Move.Lane, steps));

        return new MomentSettled(ToEvents(outcomes, pending.Minute).ToList(), result);
    }

    private List<SimulatedEvent> Strains(MatchSide side, int minute)
    {
        List<SimulatedEvent>? events = null;

        foreach (var player in side.OnPitch.ToList())
        {
            if (_random.NextDouble() >= InjuryRules.StrainChance(player.Stamina))
                continue;

            player.Injure(InjuryRules.StrainKind(_random));
            (events ??= []).Add(new SimulatedEvent(
                minute, MatchEventType.Injury, side.Team.Id, player.Id, null, _say.Strain(player)));
        }

        return events ?? [];
    }

    private IEnumerable<SimulatedEvent> ManagerActs(MatchSide side, MatchSide opponent, int minute)
    {
        if (side.Manager is null)
            return [];

        // A computer manager's half-time talk, the tone that suits the score.
        if (minute == HalfTimeTalk.Minute + 1)
            HalfTimeTalk.Give(side, HalfTimeTalk.Best(HalfTimeTalk.Of(side.Goals, opponent.Goals)), side.Goals, opponent.Goals);

        var styleBefore = side.Style;
        var instructionsBefore = side.Instructions.Copy();

        var events = side.Manager.Act(side, opponent, minute)
            .Select(change => new SimulatedEvent(
                minute,
                MatchEventType.Substitution,
                side.Team.Id,
                change.Incoming.Id,
                null,
                _say.Substitution(change.Incoming, change.Outgoing, side.Team.Name)))
            .ToList();

        // Before kick-off the plan is set without a word; a change during the
        // match is news to the man in the other dugout.
        if (minute > 1
            && TacticNote.Describe(side.Team.Name, styleBefore, side.Style, instructionsBefore, side.Instructions) is { } note)
            events.Add(new SimulatedEvent(minute, MatchEventType.TacticChange, side.Team.Id, null, null, note));

        return events;
    }

    public IReadOnlyList<PlayerAftermath> Aftermath(MatchSide side) =>
        side.Players
            .Where(p => p.OnPitch || p.SubbedOff || p.SentOff || p.Injured || p.Stamina < p.Source.Condition)
            .Select(p => new PlayerAftermath(
                p.Id,
                (int)Math.Round(p.Stamina),
                p.Injured,
                p.SentOff,
                p.YellowCards,
                p.Stats.Minutes,
                p.Stats.Rating,
                p.InjuryKind))
            .ToList();

    public TeamStrength ComputeStrength(Team team, bool isHome, TacticalStyle style, double formModifier)
    {
        var side = new MatchSide(team, isHome, style, formModifier);
        EnsureValidEleven(side);
        return new TeamStrength(side.Attack, side.Defense);
    }

    public double GoalChancePerMinute(TeamStrength attacking, TeamStrength defending)
    {
        var att = Math.Pow(attacking.Attack, EngineConstants.LaneDuelExponent);
        var def = Math.Pow(defending.Defense, EngineConstants.LaneDuelExponent);
        var pressure = att / (att + def);
        var attacksPerMinute = EngineConstants.BaseAttacksPerMatch / EngineConstants.RegularTimeMinutes / 2;
        return attacksPerMinute * pressure * EngineConstants.BaseChanceConversion * AverageShotConversion;
    }

    /// <summary>Injured and suspended players cannot start, so promote fit
    /// replacements before kick-off.</summary>
    private static void EnsureValidEleven(MatchSide side)
    {
        foreach (var unavailable in side.Players.Where(p => p.OnPitch && !p.Source.IsAvailable).ToList())
        {
            var replacement = side.Players
                .Where(p => !p.OnPitch && p.Source.IsAvailable)
                .OrderByDescending(p => p.Position == unavailable.Position)
                .ThenByDescending(p => p.Overall)
                .FirstOrDefault();

            if (replacement is null)
                continue;

            unavailable.OnPitch = false;
            replacement.OnPitch = true;

            // The replacement steps into the job, not just the shirt: whoever
            // covers an injured keeper goes in goal.
            replacement.PlayedRole = unavailable.PlayedRole;
        }
    }

    private double RandomForm() =>
        (_random.NextDouble() * 2 - 1) * EngineConstants.FormSwing;
}
