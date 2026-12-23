using TactIQ.Application.Live;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class HalfTimeTalkTests
{
    private static LiveMatchSession Session(int speed = 1)
    {
        var home = TestTeamFactory.CreateWithBench("Home", 75);
        var away = TestTeamFactory.CreateWithBench("Away", 75);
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
        return new LiveMatchSession(match, home.Id, TacticalStyle.Balanced, "4-4-2", speed, new MatchEngine(new Random(3)));
    }

    private static void PlayFirstHalf(LiveMatchSession session)
    {
        for (var minute = 0; minute < HalfTimeTalk.Minute; minute++)
            session.Tick();
    }

    [Theory]
    [InlineData(TalkTone.Calm, 2, 1, -1)]
    [InlineData(TalkTone.Encourage, 0, 2, 2)]
    [InlineData(TalkTone.Demand, -2, 1, 3)]
    public void EachToneSuitsSomeScoresAndNotOthers(TalkTone tone, int ahead, int level, int behind)
    {
        Assert.Equal(ahead, HalfTimeTalk.Percent(tone, HalfTimeTalk.Standing.Ahead));
        Assert.Equal(level, HalfTimeTalk.Percent(tone, HalfTimeTalk.Standing.Level));
        Assert.Equal(behind, HalfTimeTalk.Percent(tone, HalfTimeTalk.Standing.Behind));
    }

    [Fact]
    public void TheComputerPicksTheToneThatSuitsTheScore()
    {
        foreach (var standing in Enum.GetValues<HalfTimeTalk.Standing>())
        {
            var best = HalfTimeTalk.Best(standing);
            Assert.All(Enum.GetValues<TalkTone>(),
                tone => Assert.True(HalfTimeTalk.Percent(best, standing) >= HalfTimeTalk.Percent(tone, standing)));
        }
    }

    [Fact]
    public void TheMatchStopsAtHalfTimeUntilTheManagerSpeaks()
    {
        var session = Session();
        PlayFirstHalf(session);

        Assert.Equal(LiveMatchStatus.HalfTime, session.Status);
        Assert.Equal(3, session.Snapshot().TalkOptions!.Count);

        session.Tick();
        Assert.Equal(HalfTimeTalk.Minute, session.Minute);

        var standing = HalfTimeTalk.Of(session.HomeGoals, session.AwayGoals);
        Assert.True(session.TryTalk(TalkTone.Demand, out _));

        var state = session.Snapshot();
        Assert.Equal(LiveMatchStatus.Running, state.Status);
        Assert.Empty(state.TalkOptions!);
        Assert.Equal(TalkTone.Demand, state.HalfTimeTalk);
        // The side's captain is on the pitch, so a talk that misjudges the mood costs half.
        Assert.Equal(Captaincy.Steadied(HalfTimeTalk.Percent(TalkTone.Demand, standing)), state.HalfTimeTalkPercent);

        session.Tick();
        Assert.Equal(HalfTimeTalk.Minute + 1, session.Minute);
    }

    [Fact]
    public void TheTalkReachesEveryPlayerOfTheSideAndNoneOfTheOther()
    {
        var home = TestTeamFactory.CreateWithBench("Home", 75);
        var away = TestTeamFactory.CreateWithBench("Away", 75);
        var engine = new MatchEngine(new Random(1));
        var ours = engine.CreateSide(home, isHome: true, TacticalStyle.Balanced);
        var theirs = engine.CreateSide(away, isHome: false, TacticalStyle.Balanced);
        var striker = ours.OnPitch.First(p => p.Position == Position.FWD);
        var before = striker.Shooting;

        var percent = HalfTimeTalk.Give(ours, TalkTone.Demand, ownGoals: 0, theirGoals: 1);

        Assert.Equal(3, percent);
        Assert.All(ours.Players, p => Assert.Equal(1.03, p.Talk, 3));
        Assert.All(theirs.Players, p => Assert.Equal(1.0, p.Talk));
        Assert.True(striker.Shooting > before);
    }

    [Fact]
    public void ATalkIsRefusedOutsideHalfTime()
    {
        var session = Session();

        Assert.False(session.TryTalk(TalkTone.Calm, out var error));
        Assert.Equal("Komanda ilə yalnız fasilədə danışmaq olar.", error);
    }

    [Fact]
    public void WithoutAWordPlayGoesOnAfterTheWaitAndSoonerAtHigherSpeed()
    {
        var slow = Session(speed: 1);
        var fast = Session(speed: 4);
        PlayFirstHalf(slow);
        PlayFirstHalf(fast);
        var soon = DateTime.UtcNow + LiveMatchSession.HalfTimeWait / 2;

        Assert.False(slow.ResumeAfterHalfTimeIfDue(soon));
        Assert.Equal(LiveMatchStatus.HalfTime, slow.Status);
        Assert.True(fast.ResumeAfterHalfTimeIfDue(soon));
        Assert.Equal(LiveMatchStatus.Running, fast.Status);
        Assert.Null(fast.Snapshot().HalfTimeTalk);

        Assert.True(slow.ResumeAfterHalfTimeIfDue(DateTime.UtcNow + LiveMatchSession.HalfTimeWait));
    }

    [Fact]
    public void SkippingToTheEndSkipsTheDressingRoom()
    {
        var session = Session();
        PlayFirstHalf(session);

        session.FastForward();

        Assert.Equal(LiveMatchStatus.Finished, session.Status);
        Assert.Equal(EngineConstants.RegularTimeMinutes, session.Minute);
    }
}
