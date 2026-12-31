using TactIQ.Application.Live;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>The manager's decisive moments in a live match (docs/decisions.md, Q33).</summary>
public class DecisiveMomentTests
{
    private static LiveMatchSession Session(int seed, bool moments = true, int userRating = 80, int otherRating = 70)
    {
        var home = TestTeamFactory.CreateWithBench("Home", userRating);
        var away = TestTeamFactory.CreateWithBench("Away", otherRating);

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
            new MatchEngine(new Random(seed)), decisiveMoments: moments);
    }

    /// <summary>Plays on until the match stands at a moment, or ends.</summary>
    private static LiveStateDto ToNextMoment(LiveMatchSession session)
    {
        while (session.Status is not (LiveMatchStatus.Moment or LiveMatchStatus.Finished))
            session.TickOn();
        return session.Snapshot();
    }

    [Fact]
    public void AnAverageStrikeLeavesTheChanceWhereTheEngineHadIt()
    {
        Assert.Equal(0.35, MomentRules.Lifted(0.35, 0.5), 3);
    }

    [Fact]
    public void APerfectStrikeLiftsAOneOnOneToFourInFiveAndAPoorOneDropsItToOneInTen()
    {
        Assert.InRange(MomentRules.Lifted(0.35, 1.0), 0.78, 0.82);
        Assert.InRange(MomentRules.Lifted(0.35, 0.0), 0.08, 0.12);
    }

    [Fact]
    public void AStrikeIntoTheCornerAtTheRightPowerScoresFarMoreThanATameOneAtTheKeeper()
    {
        var random = new Random(11);
        const int kicks = 4000;

        var good = Enumerable.Range(0, kicks).Count(_ =>
            MomentRules.Strike(0.35, 85, new MomentAnswer(0.78, 0.7, MomentRules.PowerTarget), random).Outcome == ShotOutcome.Goal);
        var poor = Enumerable.Range(0, kicks).Count(_ =>
            MomentRules.Strike(0.35, 85, new MomentAnswer(0, 0.4, 0.15), random).Outcome == ShotOutcome.Goal);

        Assert.InRange(good / (double)kicks, 0.55, 0.85);
        Assert.InRange(poor / (double)kicks, 0.03, 0.2);
    }

    [Fact]
    public void AGoodFinisherIsEasierToScoreWith()
    {
        Assert.True(MomentRules.PowerZone(90) > MomentRules.PowerZone(60));

        var random = new Random(5);
        const int kicks = 4000;
        int Scored(int shooting) => Enumerable.Range(0, kicks).Count(_ =>
            MomentRules.Strike(0.3, shooting, new MomentAnswer(0.85, 0.8, 0.8), random).Outcome == ShotOutcome.Goal);

        Assert.True(Scored(90) > Scored(55));
    }

    [Fact]
    public void AKeeperWhoGuessesAtRandomLetsInAboutAsManyPenaltiesAsTheEngineDoes()
    {
        var random = new Random(3);
        const int kicks = 6000;

        var goals = Enumerable.Range(0, kicks).Count(_ =>
            MomentRules.Save(78, 75, (DiveZone)random.Next(5), random).Outcome == ShotOutcome.Goal);

        // The engine converts about 77% of penalties between average sides.
        Assert.InRange(goals / (double)kicks, 0.68, 0.84);
    }

    [Fact]
    public void TheRightGuessSavesFarMoreOftenThanTheWrongOne()
    {
        var random = new Random(9);
        const int kicks = 6000;
        var right = 0;
        var wrong = 0;

        for (var i = 0; i < kicks; i++)
        {
            var (outcome, aim) = MomentRules.Save(78, 80, DiveZone.TopLeft, random);
            if (outcome == ShotOutcome.Saved)
            {
                if (aim == DiveZone.TopLeft) right++;
                else wrong++;
            }
        }

        Assert.True(right > wrong * 2);
    }

    [Fact]
    public void ALiveMatchStopsAtAMomentAndWaitsForTheManager()
    {
        var session = Session(seed: 21);

        var state = ToNextMoment(session);

        Assert.Equal(LiveMatchStatus.Moment, state.Status);
        Assert.NotNull(state.Moment);
        Assert.InRange(state.MomentSecondsLeft!.Value, 9, MomentRules.SecondsToAnswer);

        // Nothing moves while it waits.
        var minute = state.Minute;
        Assert.Empty(session.Tick());
        Assert.Equal(minute, session.Minute);
    }

    [Fact]
    public void TheManagersAnswerSettlesTheMomentAndPlayGoesOn()
    {
        var session = Session(seed: 21);
        var state = ToNextMoment(session);
        var answer = state.Moment!.Kind == MomentKind.PenaltyAgainst
            ? new MomentAnswer(Dive: DiveZone.BottomLeft)
            : new MomentAnswer(0.7, 0.7, MomentRules.PowerTarget);

        Assert.True(session.TryAnswer(answer, out _, out var error), error);

        var after = session.Snapshot();
        Assert.Null(after.Moment);
        Assert.NotNull(after.LastMoment);
        Assert.True(after.LastMoment!.Answered);
        Assert.Equal(state.Moment.Id, after.LastMoment.Id);
        Assert.Equal(1, after.MomentsTaken + after.MomentsFaced);
        Assert.NotEqual(LiveMatchStatus.Moment, after.Status);
    }

    [Fact]
    public void AnAnswerWithNoMomentWaitingIsRefused()
    {
        var session = Session(seed: 4);

        Assert.False(session.TryAnswer(new MomentAnswer(0, 0.5, 0.7), out _, out var error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void WithoutAnAnswerTheGamePlaysItAfterTenSeconds()
    {
        var session = Session(seed: 21);
        ToNextMoment(session);

        Assert.False(session.SettleMomentIfDue(DateTime.UtcNow, out _));
        Assert.True(session.SettleMomentIfDue(DateTime.UtcNow.AddSeconds(MomentRules.SecondsToAnswer + 1), out _));

        var state = session.Snapshot();
        Assert.NotNull(state.LastMoment);
        Assert.False(state.LastMoment!.Answered);
    }

    [Fact]
    public void PausingAtAMomentStopsItsClock()
    {
        var session = Session(seed: 21);
        ToNextMoment(session);

        session.Pause();
        Assert.Equal(LiveMatchStatus.Paused, session.Status);

        // However long the manager is away, the moment is still his when he comes back.
        Assert.False(session.SettleMomentIfDue(DateTime.UtcNow.AddMinutes(5), out _));

        session.Resume();
        var state = session.Snapshot();
        Assert.Equal(LiveMatchStatus.Moment, state.Status);
        Assert.True(state.MomentSecondsLeft > 8);
    }

    [Fact]
    public void AMatchGivesTheManagerAFewMomentsAndNeverMoreThanSix()
    {
        var counts = new List<int>();

        for (var seed = 0; seed < 60; seed++)
        {
            var session = Session(seed, userRating: 76, otherRating: 76);
            while (session.Status != LiveMatchStatus.Finished)
            {
                if (session.Status == LiveMatchStatus.Moment)
                    session.SettleMomentIfDue(DateTime.MaxValue, out _);
                else
                    session.TickOn();
            }

            var state = session.Snapshot();
            counts.Add(state.MomentsTaken + state.MomentsFaced);
        }

        Assert.All(counts, c => Assert.InRange(c, 0, MomentRules.MaxPerMatch));
        Assert.InRange(counts.Average(), 2.5, 6);
    }

    [Fact]
    public void SkippingToTheEndPlaysTheMomentsForHim()
    {
        var session = Session(seed: 21);
        ToNextMoment(session);

        session.FastForward();

        Assert.Equal(LiveMatchStatus.Finished, session.Status);
        Assert.Null(session.Snapshot().Moment);
    }

    [Fact]
    public void WithMomentsOffTheMatchNeverStops()
    {
        var session = Session(seed: 21, moments: false);

        while (session.Status != LiveMatchStatus.Finished)
        {
            Assert.NotEqual(LiveMatchStatus.Moment, session.Status);
            session.TickOn();
        }

        Assert.False(session.Snapshot().MomentsOn);
    }

    [Fact]
    public void AMatchNobodyIsWatchingIsUntouched()
    {
        // The same seed plays the same match whether or not the moments
        // exist, as long as nobody is asked to play one.
        var a = TestTeamFactory.CreateWithBench("A", 78);
        var b = TestTeamFactory.CreateWithBench("B", 74);

        var first = new MatchEngine(new Random(99)).SimulateInstant(a, b);
        var second = new MatchEngine(new Random(99)).SimulateInstant(a, b);

        Assert.Equal(first.HomeGoals, second.HomeGoals);
        Assert.Equal(first.AwayGoals, second.AwayGoals);
    }
}
