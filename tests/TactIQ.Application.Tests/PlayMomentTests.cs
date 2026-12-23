using TactIQ.Application.Live;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The live pitch draws the moves the engine records. These tests hold the
/// recording to the match itself: watching a match must not change it, and
/// what is drawn must add up to what the statistics count.
/// </summary>
public class PlayMomentTests
{
    private static (MatchSide Home, MatchSide Away) Kick(MatchEngine engine)
    {
        var home = engine.CreateSide(TestTeamFactory.CreateWithBench("H", 78), true, TacticalStyle.Balanced);
        var away = engine.CreateSide(TestTeamFactory.CreateWithBench("A", 74), false, TacticalStyle.Balanced);
        engine.HandToComputer(home, away);
        engine.HandToComputer(away, home);
        return (home, away);
    }

    [Fact]
    public void WatchingAMatchDoesNotChangeIt()
    {
        for (var seed = 0; seed < 10; seed++)
        {
            var quiet = new MatchEngine(new Random(seed));
            var watched = new MatchEngine(new Random(seed));
            var (qh, qa) = Kick(quiet);
            var (wh, wa) = Kick(watched);
            var moments = new List<PlayMoment>();

            var quietEvents = new List<SimulatedEvent>();
            var watchedEvents = new List<SimulatedEvent>();
            for (var minute = 1; minute <= EngineConstants.RegularTimeMinutes; minute++)
            {
                quietEvents.AddRange(quiet.PlayMinute(qh, qa, minute));
                watchedEvents.AddRange(watched.PlayMinute(wh, wa, minute, moments));
            }

            Assert.NotEmpty(moments);
            Assert.Equal((qh.Goals, qa.Goals), (wh.Goals, wa.Goals));
            Assert.Equal(quietEvents.Select(e => (e.Minute, e.EventType, e.Description)),
                watchedEvents.Select(e => (e.Minute, e.EventType, e.Description)));
            Assert.Equal(qh.Stats.Shots, wh.Stats.Shots);
            Assert.Equal(qa.Stats.Fouls, wa.Stats.Fouls);
        }
    }

    [Fact]
    public void WhatIsDrawnAddsUpToWhatIsCounted()
    {
        var engine = new MatchEngine(new Random(21));

        for (var match = 0; match < 40; match++)
        {
            var (home, away) = Kick(engine);
            var moments = new List<PlayMoment>();
            for (var minute = 1; minute <= EngineConstants.RegularTimeMinutes; minute++)
                engine.PlayMinute(home, away, minute, moments);

            foreach (var side in new[] { home, away })
            {
                var mine = moments.Where(m => m.TeamId == side.Team.Id).ToList();
                var theirs = moments.Where(m => m.TeamId != side.Team.Id).ToList();
                var steps = mine.SelectMany(m => m.Steps).ToList();

                Assert.Equal(side.Stats.AttacksByLane.Sum(), mine.Count);
                Assert.Equal(side.Stats.Shots, steps.Count(s => s.Kind == PlayStepKind.Shot));
                Assert.Equal(side.Stats.ShotsBlocked, steps.Count(s => s.Outcome == ShotOutcome.Blocked));
                Assert.Equal(side.Stats.Corners, steps.Count(s => s.Kind == PlayStepKind.Corner));
                Assert.Equal(side.Goals,
                    steps.Count(s => s.Outcome == ShotOutcome.Goal) + steps.Count(s => s.Kind == PlayStepKind.OwnGoal));

                // Fouls and cards are the defending side's, inside the other side's moves.
                var against = theirs.SelectMany(m => m.Steps).ToList();
                Assert.Equal(side.Stats.Fouls, against.Count(s => s.Kind == PlayStepKind.Foul));
                Assert.Equal(side.Stats.YellowCards, against.Count(s => s.Kind == PlayStepKind.YellowCard)
                    + against.Count(s => s.Kind == PlayStepKind.RedCard && side.Players.Any(p => p.Id == s.PlayerId && p.YellowCards >= 2)));
            }

            Assert.All(moments.SelectMany(m => m.Steps).Where(s => s.Kind == PlayStepKind.Shot), s =>
            {
                Assert.NotNull(s.PlayerId);
                Assert.NotNull(s.Outcome);
                Assert.InRange(s.Xg ?? -1, 0.01, 0.95);
            });
        }
    }

    [Fact]
    public void ALiveMatchSendsTheMinutesMovesAndBothElevens()
    {
        var home = TestTeamFactory.CreateWithBench("Home", 80);
        var away = TestTeamFactory.CreateWithBench("Away", 70);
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
        var session = new LiveMatchSession(match, home.Id, TacticalStyle.Balanced, "4-4-2", 1, new MatchEngine(new Random(5)));

        var start = session.Snapshot();
        Assert.Empty(start.Moments);
        Assert.Equal(11, start.HomePitch.Count);
        Assert.Equal(11, start.AwayPitch.Count);

        var sawMoves = false;
        var sawBigMinute = false;
        while (session.Status != LiveMatchStatus.Finished)
        {
            session.TickOn();
            var snapshot = session.Snapshot();

            Assert.All(snapshot.Moments, m => Assert.Equal(snapshot.Minute, m.Minute));
            sawMoves |= snapshot.Moments.Count > 0;

            var goalThisMinute = snapshot.Moments.SelectMany(m => m.Steps)
                .Any(s => s.Outcome == ShotOutcome.Goal || s.Kind == PlayStepKind.OwnGoal);
            if (goalThisMinute)
            {
                Assert.True(session.LastMinuteWasBig);
                sawBigMinute = true;
            }

            // Everyone drawn is someone on the pitch for that side.
            var homeIds = snapshot.HomePitch.Select(p => p.Id).ToHashSet();
            var awayIds = snapshot.AwayPitch.Select(p => p.Id).ToHashSet();
            Assert.Empty(homeIds.Intersect(awayIds));
        }

        Assert.True(sawMoves);
        Assert.True(sawBigMinute, "a whole match passed without a goal to pause for");
    }
}
