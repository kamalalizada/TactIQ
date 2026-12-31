using TactIQ.Application.Live;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>A level tie's shoot-out, played by the manager in his live match (docs/decisions.md, Q33).</summary>
public class LiveShootoutTests
{
    private static (MatchSide Home, MatchSide Away) Sides(int seed = 1)
    {
        var engine = new MatchEngine(new Random(seed));
        var home = TestTeamFactory.CreateWithBench("Home", 78);
        var away = TestTeamFactory.CreateWithBench("Away", 74);
        return (engine.CreateSide(home, isHome: true, TacticalStyle.Balanced),
                engine.CreateSide(away, isHome: false, TacticalStyle.Balanced));
    }

    private static LiveMatchSession Session(int seed, TieDecider? tie, bool moments = true)
    {
        var home = TestTeamFactory.CreateWithBench("Home", 76);
        var away = TestTeamFactory.CreateWithBench("Away", 76);

        var match = new Match
        {
            Id = Guid.NewGuid(),
            CompetitionId = Guid.NewGuid(),
            Competition = new Competition { SeasonId = Guid.NewGuid() },
            HomeTeamId = home.Id,
            AwayTeamId = away.Id,
            HomeTeam = home,
            AwayTeam = away
        };

        return new LiveMatchSession(match, home.Id, TacticalStyle.Balanced, "4-4-2", 1,
            new MatchEngine(new Random(seed)), decisiveMoments: moments, tie: tie, random: new Random(seed));
    }

    /// <summary>Plays the ninety minutes, letting every moment in them go by.</summary>
    private static void PlayNinety(LiveMatchSession session)
    {
        while (session.Status is LiveMatchStatus.Running or LiveMatchStatus.Moment or LiveMatchStatus.HalfTime)
        {
            if (session.Status == LiveMatchStatus.Moment)
                session.SettleMomentIfDue(DateTime.MaxValue, out _);
            else
                session.TickOn();
        }
    }

    /// <summary>A session whose ninety minutes end level, for a tie that starts at nil each.</summary>
    private static LiveMatchSession LevelAfterNinety(bool moments = true)
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var session = Session(seed, new TieDecider(), moments);
            PlayNinety(session);
            if (session.HomeGoals == session.AwayGoals)
                return session;
        }

        throw new InvalidOperationException("No level match in 200 seeds.");
    }

    [Fact]
    public void TheHomeSideKicksFirstAndTheKicksAlternate()
    {
        var (home, away) = Sides();
        var shootout = new Shootout(home, away, userIsHome: true);
        var random = new Random(3);

        var kinds = new List<MomentKind>();
        while (!shootout.IsOver)
        {
            kinds.Add(shootout.NextKick(90).Kind);
            shootout.Settle(null, null, random);
        }

        var kicks = shootout.Snapshot(false, null).Kicks;
        Assert.Equal(home.Team.Id, kicks[0].TeamId);
        for (var i = 1; i < kicks.Count; i++)
            Assert.NotEqual(kicks[i - 1].TeamId, kicks[i].TeamId);

        // His own kicks he takes; theirs he keeps goal for.
        Assert.All(kinds.Where((_, i) => i % 2 == 0), k => Assert.Equal(MomentKind.ShootoutKick, k));
        Assert.All(kinds.Where((_, i) => i % 2 == 1), k => Assert.Equal(MomentKind.ShootoutSave, k));
    }

    [Fact]
    public void ItEndsAsSoonAsOneSideCannotCatchTheOtherAndNeverLevel()
    {
        for (var seed = 0; seed < 300; seed++)
        {
            var (home, away) = Sides(seed);
            var shootout = new Shootout(home, away, userIsHome: seed % 2 == 0);
            shootout.PlayOut(90, null, new Random(seed));

            var state = shootout.Snapshot(false, null);
            Assert.True(state.Over);
            Assert.NotEqual(state.HomeScore, state.AwayScore);
            Assert.Equal(state.HomeScore > state.AwayScore ? home.Team.Id : away.Team.Id, state.WinnerId);

            var homeKicks = state.Kicks.Count(k => k.TeamId == home.Team.Id);
            var awayKicks = state.Kicks.Count(k => k.TeamId == away.Team.Id);

            if (homeKicks > Shootout.Regulation)
                Assert.Equal(homeKicks, awayKicks);   // sudden death goes in pairs
            else
                Assert.InRange(homeKicks - awayKicks, 0, 1);
        }
    }

    [Fact]
    public void UnplayedKicksGoInAboutAsOftenAsRealOnesDo()
    {
        int goals = 0, kicks = 0;
        for (var seed = 0; seed < 300; seed++)
        {
            var (home, away) = Sides(seed);
            var shootout = new Shootout(home, away, userIsHome: true);
            shootout.PlayOut(90, null, new Random(seed));

            var state = shootout.Snapshot(false, null);
            kicks += state.Kicks.Count;
            goals += state.Kicks.Count(k => k.Outcome == ShotOutcome.Goal);
        }

        Assert.InRange(goals / (double)kicks, 0.68, 0.84);
    }

    [Fact]
    public void TheManagersOrderKicksFirstAndTheRestOfTheElevenFollow()
    {
        var (home, away) = Sides();
        var shootout = new Shootout(home, away, userIsHome: true);
        var eleven = home.OnPitch.ToList();
        var chosen = new[] { eleven[7].Id, eleven[2].Id, eleven[9].Id };

        Assert.True(shootout.TrySetOrder(chosen, out _));

        var order = shootout.Snapshot(true, 20).Order;
        Assert.Equal(chosen, order.Take(3).Select(t => t.PlayerId));
        Assert.Equal(eleven.Select(p => p.Id).Order(), order.Select(t => t.PlayerId).Order());

        Assert.Equal(eleven[7].Id, shootout.NextKick(90).ShooterId);
    }

    [Fact]
    public void AnOrderNamingAManOffThePitchOrTwiceIsRefused()
    {
        var (home, away) = Sides();
        var shootout = new Shootout(home, away, userIsHome: true);
        var benchman = home.Bench.First();
        var starter = home.OnPitch.First();

        Assert.False(shootout.TrySetOrder([benchman.Id], out _));
        Assert.False(shootout.TrySetOrder([starter.Id, starter.Id], out _));
    }

    [Fact]
    public void ALevelTieGoesToPenaltiesAndWaitsForTheOrderOfTakers()
    {
        var session = LevelAfterNinety();
        var state = session.Snapshot();

        Assert.Equal(LiveMatchStatus.PenaltyOrder, state.Status);
        Assert.NotNull(state.Shootout);
        Assert.True(state.Shootout!.ChoosingOrder);
        Assert.Equal(11, state.Shootout.Order.Count);
        Assert.Null(session.ShootoutScore);
    }

    [Fact]
    public void WithoutAnOrderTheSuggestedOneKicksAfterTwentySeconds()
    {
        var session = LevelAfterNinety();

        Assert.False(session.StartShootoutIfDue(DateTime.UtcNow));
        Assert.True(session.StartShootoutIfDue(DateTime.UtcNow + Shootout.OrderWait + TimeSpan.FromSeconds(1)));

        session.Tick();
        var state = session.Snapshot();
        Assert.Equal(LiveMatchStatus.Moment, state.Status);
        Assert.Equal(MomentKind.ShootoutKick, state.Moment!.Kind);
        Assert.Equal(state.Shootout!.Order[0].PlayerId, state.Moment.ShooterId);
    }

    [Fact]
    public void EveryKickIsAMomentAndTheScoreIsKeptForTheRecord()
    {
        var session = LevelAfterNinety();
        var first = session.Snapshot().Shootout!.Order[0].PlayerId;
        Assert.True(session.TrySetShootoutOrder([first], out _));

        var kicks = 0;
        while (session.Status != LiveMatchStatus.Finished)
        {
            session.Tick();
            var moment = session.Snapshot().Moment!;
            var answer = moment.Kind == MomentKind.ShootoutKick
                ? new MomentAnswer(0.8, 0.7, MomentRules.PowerTarget)
                : new MomentAnswer(Dive: DiveZone.BottomLeft);
            Assert.True(session.TryAnswer(answer, out _, out _));
            Assert.True(session.Snapshot().LastMoment!.Answered);
            kicks++;
        }

        var score = session.ShootoutScore;
        Assert.NotNull(score);
        Assert.NotEqual(score!.Value.Home, score.Value.Away);
        Assert.Equal(kicks, session.Snapshot().Shootout!.Kicks.Count);

        // The kicks are no goals of the match.
        Assert.Equal(session.HomeGoals, session.AwayGoals);
    }

    [Fact]
    public void SkippingToTheEndPlaysTheShootoutForHim()
    {
        var session = LevelAfterNinety();
        session.FastForward();

        Assert.Equal(LiveMatchStatus.Finished, session.Status);
        Assert.NotNull(session.ShootoutScore);
    }

    [Fact]
    public void WithMomentsOffALevelTieIsLeftToTheCup()
    {
        var session = LevelAfterNinety(moments: false);

        Assert.Equal(LiveMatchStatus.Finished, session.Status);
        Assert.Null(session.ShootoutScore);
    }

    [Fact]
    public void AMatchThatDecidesNoTieNeverGoesToPenalties()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var session = Session(seed, tie: null);
            PlayNinety(session);
            Assert.Equal(LiveMatchStatus.Finished, session.Status);
        }
    }

    [Fact]
    public void AGoalUpFromTheFirstLegIsNoShootoutAfterALevelSecondLeg()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var session = Session(seed, new TieDecider(HomeEarlier: 1, AwayEarlier: 0));
            PlayNinety(session);
            if (session.HomeGoals != session.AwayGoals)
                continue;

            Assert.Equal(LiveMatchStatus.Finished, session.Status);
            return;
        }

        throw new InvalidOperationException("No level match in 200 seeds.");
    }
}
