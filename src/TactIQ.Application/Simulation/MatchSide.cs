using TactIQ.Application.Seeding;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Simulation;

/// <summary>One team's live state during a match: who is on the pitch, how tired
/// they are, and what the manager has told them to do.</summary>
public class MatchSide
{
    public MatchSide(Team team, bool isHome, TacticalStyle style, double form)
    {
        Team = team;
        IsHome = isHome;
        Style = style;
        Form = form;
        Players = team.Players.Select(p => new MatchPlayer(p)).ToList();
        Stats = new TeamStatLine { TeamId = team.Id };
        Instructions = (team.Instructions ?? new TeamInstructions()).Copy();
        ApplyFormation(team.Formation);
    }

    /// <summary>Tonight's instructions: the club's standing ones, which the
    /// manager or the computer may change as the match goes.</summary>
    public TeamInstructions Instructions { get; set; }

    /// <summary>
    /// Tells each starter which job they are filling tonight: the one their
    /// spot asks for when the manager placed them by hand, otherwise the one
    /// their slot in the shape asks for. A player in a job meant for somebody
    /// else plays below their rating, which is what makes fielding a left-back
    /// on the right, or a winger up front, cost something. Substitutes keep
    /// their own role until they come on.
    /// </summary>
    private void ApplyFormation(string formation)
    {
        foreach (var player in Players.Where(p => p.OnPitch))
            player.PlayedRole = player.LineupRole
                ?? FormationShape.RoleForSlot(formation, player.LineupSlot, player.NaturalRole);
    }

    public Team Team { get; }
    public bool IsHome { get; }
    public TacticalStyle Style { get; set; }
    public double Form { get; }
    public List<MatchPlayer> Players { get; }

    /// <summary>Who picks the changes: null for the manager playing the game,
    /// or the computer for every other club.</summary>
    public AiManager? Manager { get; set; }

    /// <summary>
    /// The manager's decisive moments, on his side of a live match only: a
    /// clear chance or a penalty stops there for him to play.
    /// </summary>
    public MomentPolicy? Moments { get; set; }

    public TeamStatLine Stats { get; }

    public int SubstitutionsUsed { get; private set; }

    /// <summary>Distinct minutes in which changes were made; the laws allow three.</summary>
    public HashSet<int> SubstitutionWindows { get; } = [];

    public IEnumerable<MatchPlayer> OnPitch => Players.Where(p => p.OnPitch);
    public IEnumerable<MatchPlayer> Bench => Players.Where(p => !p.OnPitch && !p.SentOff && !p.Injured && !p.SubbedOff && p.Source.IsAvailable);
    public int Goals { get; set; }

    public MatchPlayer? Keeper => OnPitch.FirstOrDefault(p => p.Position == Position.GK);

    /// <summary>Sum of what the men on the pitch put into the middle of the
    /// pitch, so a running total of possession can be kept.</summary>
    private double _possessionShareSum;
    private int _possessionMinutes;

    // ---- Strength by channel -------------------------------------------------

    private double StyleAttack => Style switch
    {
        TacticalStyle.Attacking => EngineConstants.AttackingAttackBonus,
        TacticalStyle.Defensive => EngineConstants.DefensiveAttackPenalty,
        _ => 1.0
    };

    private double StyleDefence => Style switch
    {
        TacticalStyle.Defensive => EngineConstants.DefensiveDefenseBonus,
        TacticalStyle.Attacking => EngineConstants.AttackingDefensePenalty,
        _ => 1.0
    };

    /// <summary>
    /// Threat down one channel: every player's share of it times what he
    /// brings, summed. Home support and the day's form lift it; the
    /// manager's instructions push it up or down.
    /// </summary>
    public double LaneAttack(Lane lane)
    {
        var total = OnPitch.Sum(p => LaneShares.For(p.PlayedRole).Attack[(int)lane] * LaneShares.AttackScore(p, lane));
        var rating = total * StyleAttack * FormFactor
            * (1 + InstructionEffects.DirectAttack * Instructions.Direct());

        // A crowd lifts the attack; it does not make defenders tackle better,
        // and applying it to both would cancel out in every ratio the engine takes.
        if (IsHome)
            rating *= EngineConstants.HomeAdvantage;

        return Math.Max(1.0, rating);
    }

    /// <summary>Cover in one channel, summed the same way.</summary>
    public double LaneDefence(Lane lane)
    {
        var total = OnPitch.Sum(p => LaneShares.For(p.PlayedRole).Defence[(int)lane] * LaneShares.DefenceScore(p));
        var instructions = (1 + InstructionEffects.PressingDefence * Instructions.Pressing())
            * (1 - InstructionEffects.LineCompactness * Instructions.Line());
        return Math.Max(1.0, total * StyleDefence * FormFactor * instructions);
    }

    /// <summary>Control of the ball, which decides who gets the next attack.</summary>
    public double Possession
    {
        get
        {
            var total = OnPitch.Sum(p => LaneShares.For(p.PlayedRole).Possession * LaneShares.PossessionScore(p));
            var rating = total * FormFactor
                * (1 + InstructionEffects.PressingPossession * Instructions.Pressing())
                * (1 - InstructionEffects.TempoPossession * Instructions.Tempo())
                * (1 + InstructionEffects.LinePossession * Instructions.Line())
                * (1 - InstructionEffects.DirectPossession * Instructions.Direct());
            if (IsHome)
                rating *= EngineConstants.HomePossessionBoost;
            return Math.Max(1.0, rating);
        }
    }

    // ---- What the instructions change ----------------------------------------

    /// <summary>How often this side's spells on the ball turn into attacks.</summary>
    public double AttackRate => 1 + InstructionEffects.TempoAttacks * Instructions.Tempo();

    /// <summary>How clean the chances this side makes are.</summary>
    public double ChanceQualityFactor =>
        (1 - InstructionEffects.TempoChanceQuality * Instructions.Tempo())
        * (1 - InstructionEffects.DirectChanceQuality * Instructions.Direct());

    /// <summary>How much faster than normal the legs go.</summary>
    public double StaminaFactor =>
        (1 + InstructionEffects.PressingStamina * Instructions.Pressing())
        * (1 + InstructionEffects.TempoStamina * Instructions.Tempo());

    /// <summary>How much more often this side fouls when defending.</summary>
    public double FoulFactor => 1 + InstructionEffects.PressingFouls * Instructions.Pressing();

    /// <summary>How much more this side sends its attacks down a channel.</summary>
    public double LaneWeight(Lane lane) => lane == Lane.Centre
        ? 1 - InstructionEffects.WidthCentre * Instructions.Width()
        : 1 + InstructionEffects.WidthFlanks * Instructions.Width();

    /// <summary>Added to the share of flank attacks that end in a cross.</summary>
    public double CrossShift => InstructionEffects.WidthCrosses * Instructions.Width();

    /// <summary>
    /// How much better a chance is for a shooter against this side's back
    /// line. A high line is caught by pace in behind; a deep one takes the
    /// space away. The faster the shooter is than the back line, the more
    /// it matters.
    /// </summary>
    public double LineExposureTo(MatchPlayer shooter)
    {
        var line = Instructions.Line();
        if (line == 0)
            return 1.0;

        var defenders = OnPitch.Where(p => p.Position == Position.DEF).ToList();
        var linePace = defenders.Count == 0 ? 65.0 : defenders.Average(p => p.Pace);
        var edge = Math.Clamp(1 + (shooter.Pace - linePace) / InstructionEffects.LinePaceScale, 0.3, 2.0);
        return Math.Max(0.5, 1 + InstructionEffects.LineExposure * line * edge);
    }

    /// <summary>The day's form as a multiplier: a few per cent either way.</summary>
    private double FormFactor => 1.0 + Form / 100.0;

    /// <summary>All three channels together, for summaries and previews.</summary>
    public double Attack => LaneShares.All.Sum(LaneAttack);

    public double Defense => LaneShares.All.Sum(LaneDefence);

    // ---- The match as it goes ------------------------------------------------

    /// <summary>Marks who started, once the line-up is settled.</summary>
    public void KickOff()
    {
        foreach (var p in OnPitch)
            p.Stats.Started = true;
    }

    /// <summary>One minute passes: legs tire and minutes are counted.</summary>
    public void TickMinute(double staminaCost)
    {
        var cost = staminaCost * StaminaFactor;
        foreach (var player in OnPitch)
        {
            player.Drain(cost);
            player.Stats.Minutes++;
        }
    }

    /// <summary>Kept for callers that only want the legs to tire.</summary>
    public void DrainOnPitch(double cost)
    {
        foreach (var player in OnPitch)
            player.Drain(cost);
    }

    public void RecordPossession(double share)
    {
        _possessionShareSum += share;
        _possessionMinutes++;
        Stats.Possession = (int)Math.Round(100.0 * _possessionShareSum / _possessionMinutes);
    }

    /// <summary>
    /// Takes one man off and puts another on. The newcomer steps into the
    /// job the departing player was doing when the two play the same line,
    /// and otherwise plays his own position, which changes the shape.
    /// </summary>
    public bool TrySubstitute(MatchPlayer outgoing, MatchPlayer incoming, int minute, out string error)
    {
        if (SubstitutionsUsed >= SquadRules.MaxSubstitutions)
        {
            error = $"{SquadRules.MaxSubstitutions} əvəzetmənin hamısı edilib.";
            return false;
        }

        if (!Players.Contains(outgoing) || !Players.Contains(incoming))
        {
            error = "Hər iki oyunçu sizin komandanızdan olmalıdır.";
            return false;
        }

        if (outgoing.SubbedOff || (!outgoing.OnPitch && !outgoing.Injured))
        {
            error = "Çıxan oyunçu meydanda deyil.";
            return false;
        }

        if (incoming.OnPitch)
        {
            error = "Daxil olan oyunçu artıq meydandadır.";
            return false;
        }

        if (incoming.SentOff || incoming.Injured || incoming.SubbedOff)
        {
            error = "Bu oyunçu meydana çıxa bilməz.";
            return false;
        }

        var role = outgoing.PlayedRole;
        outgoing.OnPitch = false;
        outgoing.SubbedOff = true;
        incoming.OnPitch = true;

        if (RoleFitness.LineOf(incoming.NaturalRole) == RoleFitness.LineOf(role))
            incoming.PlayedRole = role;

        SubstitutionsUsed++;
        SubstitutionWindows.Add(minute);
        Stats.Substitutions++;

        error = string.Empty;
        return true;
    }

    /// <summary>The players' rows, rated, at the final whistle.</summary>
    public IEnumerable<PlayerStatLine> PlayerLines() =>
        Players.Where(p => p.Stats.Minutes > 0 || p.Stats.Started).Select(p => p.Stats);
}
