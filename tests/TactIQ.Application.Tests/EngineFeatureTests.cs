using TactIQ.Application.Live;
using TactIQ.Application.Seeding;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// Proves the engine's newer parts change matches, not only that they run:
/// shapes put weight into channels, the computer manager reacts to the
/// score, set pieces reward strength in the air, and the statistics add up.
/// </summary>
public class EngineFeatureTests
{
    // ---- Helpers --------------------------------------------------------------

    /// <summary>Re-casts one starter as a natural player of another job, shaped for it.</summary>
    private static Player Recast(Team team, PlayerRole from, PlayerRole to, int level = 75, int skip = 0)
    {
        var player = team.Players.Where(p => p.IsStarter && p.Role == from).Skip(skip).First();
        player.Role = to;
        player.LineupRole = to;
        player.Position = RoleFitness.LineOf(to);
        player.Shaped(level);
        return player;
    }

    private static MatchSide Side(Team team, bool home = true) =>
        new MatchEngine(new Random(1)).CreateSide(team, home, TacticalStyle.Balanced);

    private static List<MatchSimulationResult> Play(Func<Team> home, Func<Team> away, int n, int seed = 9)
    {
        var engine = new MatchEngine(new Random(seed));
        return Enumerable.Range(0, n).Select(_ => engine.SimulateInstant(home(), away())).ToList();
    }

    // ---- Channels -------------------------------------------------------------

    [Fact]
    public void AnExtraForwardAddsThreatAndTakesCoverAway()
    {
        var flat = TestTeamFactory.CreateWithBench("Flat", 75);
        var bold = TestTeamFactory.CreateWithBench("Bold", 75);
        Recast(bold, PlayerRole.CB, PlayerRole.ST);

        var a = Side(flat);
        var b = Side(bold);

        Assert.True(b.LaneAttack(Lane.Centre) > a.LaneAttack(Lane.Centre) * 1.2);
        Assert.True(b.LaneDefence(Lane.Centre) < a.LaneDefence(Lane.Centre) * 0.85);
    }

    [Fact]
    public void WingersSendTheGameDownTheFlanks()
    {
        Team Wide()
        {
            var t = TestTeamFactory.CreateWithBench("Wide", 75);
            Recast(t, PlayerRole.LM, PlayerRole.LW);
            Recast(t, PlayerRole.RM, PlayerRole.RW);
            return t;
        }

        Team Narrow()
        {
            var t = TestTeamFactory.CreateWithBench("Narrow", 75);
            Recast(t, PlayerRole.LM, PlayerRole.CAM);
            Recast(t, PlayerRole.RM, PlayerRole.CDM);
            return t;
        }

        static double WideShare(IEnumerable<MatchSimulationResult> rs) =>
            rs.Average(r =>
            {
                var lanes = r.Statistics!.Home.AttacksByLane;
                return (lanes[0] + lanes[2]) / (double)Math.Max(1, lanes.Sum());
            });

        var wide = WideShare(Play(Wide, () => TestTeamFactory.CreateWithBench("Opp", 75), 150));
        var narrow = WideShare(Play(Narrow, () => TestTeamFactory.CreateWithBench("Opp", 75), 150));

        Assert.True(wide > narrow + 0.15, $"wide {wide:P0} narrow {narrow:P0}");
    }

    [Fact]
    public void AQuickWingerTormentsASlowFullBack()
    {
        var attackers = TestTeamFactory.CreateWithBench("Att", 75);
        Recast(attackers, PlayerRole.LM, PlayerRole.LW).Pace = 92;

        Team Opponent(int fullBackPace)
        {
            var t = TestTeamFactory.CreateWithBench("Def", 75);
            t.Players.First(p => p.IsStarter && p.Role == PlayerRole.RB).Pace = fullBackPace;
            return t;
        }

        var att = Side(attackers);
        var slow = AttackResolver.Pressure(att, Side(Opponent(50), home: false), Lane.Left);
        var quick = AttackResolver.Pressure(att, Side(Opponent(92), home: false), Lane.Left);

        Assert.True(slow > quick, $"slow {slow:F3} quick {quick:F3}");
    }

    [Fact]
    public void WingBacksCloseTheFlanksAndThinTheMiddle()
    {
        var flat = TestTeamFactory.CreateWithBench("Flat", 75);
        var fiveAtTheBack = TestTeamFactory.CreateWithBench("Five", 75);
        Recast(fiveAtTheBack, PlayerRole.LB, PlayerRole.LWB);
        Recast(fiveAtTheBack, PlayerRole.RB, PlayerRole.RWB);
        Recast(fiveAtTheBack, PlayerRole.LM, PlayerRole.CB);
        Recast(fiveAtTheBack, PlayerRole.RM, PlayerRole.CM);

        var a = Side(flat);
        var b = Side(fiveAtTheBack);

        Assert.True(b.LaneDefence(Lane.Centre) > a.LaneDefence(Lane.Centre));
        Assert.True(b.LaneAttack(Lane.Left) < a.LaneAttack(Lane.Left));
    }

    // ---- The computer manager -------------------------------------------------

    [Fact]
    public void AWeakSideSitsDeepAndAStrongOneGoesAtIt()
    {
        var weak = Side(TestTeamFactory.CreateWithBench("Weak", 66));
        var strong = Side(TestTeamFactory.CreateWithBench("Strong", 82), home: false);

        Assert.Equal(TacticalStyle.Defensive, AiManager.StyleFor(weak, strong));
        Assert.Equal(TacticalStyle.Attacking, AiManager.StyleFor(strong, weak));
    }

    [Fact]
    public void TheScoreChangesHowTheComputerPlays()
    {
        var own = Side(TestTeamFactory.CreateWithBench("Own", 75));
        var opp = Side(TestTeamFactory.CreateWithBench("Opp", 75), home: false);
        var manager = new AiManager(new Random(1), windows: [100, 101, 102]);
        manager.PrepareMatch(own, opp);

        opp.Goals = 1;
        manager.Act(own, opp, 61);
        Assert.Equal(TacticalStyle.Attacking, own.Style);

        own.Goals = 2;
        manager.Act(own, opp, 76);
        Assert.Equal(TacticalStyle.Defensive, own.Style);
    }

    [Fact]
    public void AnInjuredPlayerIsReplacedAtOnceByAManForHisJob()
    {
        var own = Side(TestTeamFactory.CreateWithBench("Own", 75));
        var opp = Side(TestTeamFactory.CreateWithBench("Opp", 75), home: false);
        var manager = new AiManager(new Random(1), windows: [100, 101, 102]);

        var hurt = own.OnPitch.First(p => p.PlayedRole == PlayerRole.CB);
        hurt.Injure();

        var changes = manager.Act(own, opp, 20);

        var change = Assert.Single(changes);
        Assert.Same(hurt, change.Outgoing);
        Assert.Equal(PlayerRole.CB, change.Incoming.PlayedRole);
        Assert.True(change.Incoming.OnPitch);
        Assert.Equal(11, own.OnPitch.Count());
    }

    [Fact]
    public void ChasingTheGameBringsOnAForward()
    {
        var own = Side(TestTeamFactory.CreateWithBench("Own", 75));
        var opp = Side(TestTeamFactory.CreateWithBench("Opp", 75), home: false);
        var manager = new AiManager(new Random(1), windows: [66, 101, 102]);
        manager.PrepareMatch(own, opp);
        opp.Goals = 1;

        var forwardsBefore = own.OnPitch.Count(p => p.Position == Position.FWD);
        var changes = manager.Act(own, opp, 66);

        Assert.Contains(changes, c => c.Incoming.Position == Position.FWD && c.Outgoing.Position != Position.FWD);
        Assert.True(own.OnPitch.Count(p => p.Position == Position.FWD) > forwardsBefore);
        Assert.Null(LineupRules.Problem(own.OnPitch.Select(p => p.PlayedRole).ToList()));
    }

    [Fact]
    public void ATiredStarterIsRestedWhenAFreshDeputyIsClose()
    {
        var team = TestTeamFactory.CreateWithBench("Own", 75);
        var starter = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.RB);
        starter.Condition = 50;
        var deputy = team.Players.First(p => !p.IsStarter && p.Role == PlayerRole.RB);
        deputy.Condition = 100;

        var side = Side(team);
        AiManager.Rotate(side);

        Assert.False(side.Players.First(p => p.Id == starter.Id).OnPitch);
        Assert.True(side.Players.First(p => p.Id == deputy.Id).OnPitch);
    }

    [Fact]
    public void AStarWornDownGivesWayToAFresherDeputyWhoWouldPlayBetterToday()
    {
        var team = TestTeamFactory.CreateWithBench("Own", 75);
        var star = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.RB);
        var deputy = team.Players.First(p => !p.IsStarter && p.Role == PlayerRole.RB);
        star.Overall = 86;
        deputy.Overall = 81;

        // At 60 the star plays like a 77; the fresh 81 is better today.
        star.Condition = 60;
        deputy.Condition = 100;
        var side = Side(team);
        AiManager.Rotate(side);
        Assert.False(side.Players.First(p => p.Id == star.Id).OnPitch);
        Assert.True(side.Players.First(p => p.Id == deputy.Id).OnPitch);

        // At 90 he is still the better man, so he plays.
        star.Condition = 90;
        side = Side(team);
        AiManager.Rotate(side);
        Assert.True(side.Players.First(p => p.Id == star.Id).OnPitch);
        Assert.False(side.Players.First(p => p.Id == deputy.Id).OnPitch);
    }

    [Fact]
    public void ATiredKeeperIsRestedOnlyForAnotherKeeper()
    {
        var team = TestTeamFactory.CreateWithBench("Own", 75);
        var keeper = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.GK);
        keeper.Condition = 40;
        foreach (var p in team.Players.Where(p => !p.IsStarter && p.Role == PlayerRole.GK))
            p.MatchesInjured = 2;

        var side = Side(team);
        AiManager.Rotate(side);

        Assert.True(side.Players.First(p => p.Id == keeper.Id).OnPitch);
        Assert.Single(side.OnPitch, p => p.PlayedRole == PlayerRole.GK);
    }

    [Fact]
    public void TheComputerKeepsToTheSubstitutionLaws()
    {
        var engine = new MatchEngine(new Random(3));

        for (var i = 0; i < 200; i++)
        {
            var home = engine.CreateSide(TestTeamFactory.CreateWithBench("H", 75), true, TacticalStyle.Balanced);
            var away = engine.CreateSide(TestTeamFactory.CreateWithBench("A", 75), false, TacticalStyle.Balanced);
            engine.HandToComputer(home, away);
            engine.HandToComputer(away, home);

            for (var minute = 1; minute <= EngineConstants.RegularTimeMinutes; minute++)
                engine.PlayMinute(home, away, minute);

            foreach (var side in new[] { home, away })
            {
                Assert.InRange(side.SubstitutionsUsed, 0, SquadRules.MaxSubstitutions);
                Assert.InRange(side.SubstitutionWindows.Count, 0, AiManager.MaxWindows);
                Assert.True(side.OnPitch.Count() <= 11);
                Assert.All(side.Players.Where(p => p.SubbedOff), p => Assert.False(p.OnPitch));
            }
        }
    }

    // ---- Set pieces -----------------------------------------------------------

    [Fact]
    public void StrengthInTheAirWinsSetPieces()
    {
        Team Tall()
        {
            var t = TestTeamFactory.CreateWithBench("Tall", 75);
            foreach (var p in t.Players.Where(p => p.Position != Position.GK))
                p.Physical = 92;
            return t;
        }

        Team Short()
        {
            var t = TestTeamFactory.CreateWithBench("Short", 75);
            foreach (var p in t.Players.Where(p => p.Position != Position.GK))
                p.Physical = 55;
            return t;
        }

        var results = Play(Tall, Short, 300);
        var tall = results.Sum(r => r.Statistics!.Home.SetPieceGoals);
        var small = results.Sum(r => r.Statistics!.Away.SetPieceGoals);

        Assert.True(tall > small * 1.3, $"tall {tall} short {small}");
    }

    [Fact]
    public void EachSidesBestManTakesItsSetPieces()
    {
        var team = TestTeamFactory.CreateWithBench("Own", 75);
        var finisher = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.CM);
        finisher.Shooting = 95;
        var passer = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.LM);
        passer.Passing = 97;

        var side = Side(team);

        Assert.Equal(finisher.Id, AttackResolver.PenaltyTaker(side)!.Id);
        Assert.Equal(passer.Id, AttackResolver.CornerTaker(side)!.Id);
    }

    // ---- Statistics -----------------------------------------------------------

    [Fact]
    public void TheNumbersAddUp()
    {
        foreach (var r in Play(() => TestTeamFactory.CreateWithBench("H", 78), () => TestTeamFactory.CreateWithBench("A", 72), 200))
        {
            var s = r.Statistics!;
            var home = s.Players.Where(p => p.TeamId == s.Home.TeamId).ToList();
            var away = s.Players.Where(p => p.TeamId == s.Away.TeamId).ToList();

            Assert.InRange(s.Home.Possession + s.Away.Possession, 99, 101);

            // An own goal counts for the other side, never for the man who scored it.
            Assert.Equal(r.HomeGoals, home.Sum(p => p.Goals) + away.Sum(p => p.OwnGoals));
            Assert.Equal(r.AwayGoals, away.Sum(p => p.Goals) + home.Sum(p => p.OwnGoals));

            Assert.Equal(s.Home.Shots, home.Sum(p => p.Shots));
            Assert.True(s.Home.ShotsOnTarget <= s.Home.Shots);
            Assert.True(s.Home.SetPieceGoals <= r.HomeGoals);
            Assert.InRange(home.Sum(p => p.Minutes), 1, 11 * EngineConstants.RegularTimeMinutes);
            Assert.Equal(11, home.Count(p => p.Started));
            Assert.Contains(s.Players, p => p.PlayerId == s.PlayerOfTheMatchId);
        }
    }

    [Fact]
    public void AMatchSettledAtOnceKeepsOnlyTheEventsWorthReading()
    {
        var r = Play(() => TestTeamFactory.CreateWithBench("H", 75), () => TestTeamFactory.CreateWithBench("A", 75), 50);

        Assert.All(r.SelectMany(x => x.Events), e =>
            Assert.DoesNotContain(e.EventType, new[] { MatchEventType.Save, MatchEventType.ShotOffTarget }));
        Assert.True(r.Sum(x => x.Statistics!.Home.Shots) > 0);
    }

    [Fact]
    public void TheFeedSpeaksAzerbaijani()
    {
        var r = Play(() => TestTeamFactory.CreateWithBench("H", 75), () => TestTeamFactory.CreateWithBench("A", 75), 50);
        var lines = r.SelectMany(x => x.Events).Select(e => e.Description).ToList();

        Assert.Contains(lines, l => l.StartsWith("QOL!"));
        Assert.Contains(lines, l => l.StartsWith("Əvəzetmə"));
        Assert.DoesNotContain(lines, l => l.Contains(" scores ") || l.Contains(" is booked") || l.Contains(" replaces "));
    }

    [Fact]
    public void ALiveMatchHasAComputerOpponentAndTheSameBooks()
    {
        var subsByOpponent = 0;

        for (var seed = 0; seed < 20; seed++)
        {
            var home = TestTeamFactory.CreateWithBench("Home", 75);
            var away = TestTeamFactory.CreateWithBench("Away", 75);
            var match = new Match
            {
                Id = Guid.NewGuid(),
                CompetitionId = Guid.NewGuid(),
                Competition = new Competition { Id = Guid.NewGuid(), SeasonId = Guid.NewGuid() },
                HomeTeamId = home.Id,
                HomeTeam = home,
                AwayTeamId = away.Id,
                AwayTeam = away
            };

            var session = new LiveMatchSession(match, home.Id, TacticalStyle.Balanced, "4-4-2", 1, new MatchEngine(new Random(seed)));

            var snapshot = session.Snapshot();
            Assert.Equal(3, snapshot.Lanes.Count);
            Assert.All(snapshot.Lanes, l => Assert.InRange(l.HomeChance, 1, 99));

            session.FastForward();

            Assert.NotNull(session.Statistics);
            Assert.Equal(session.HomeGoals + session.AwayGoals,
                session.Statistics!.Players.Sum(p => p.Goals + p.OwnGoals));

            subsByOpponent += session.Events.Count(e => e.EventType == MatchEventType.Substitution && e.TeamId == away.Id);
            Assert.DoesNotContain(session.Events, e => e.EventType == MatchEventType.Substitution && e.TeamId == home.Id);
        }

        Assert.True(subsByOpponent > 20, $"the computer made only {subsByOpponent} changes in 20 matches");
    }
}
