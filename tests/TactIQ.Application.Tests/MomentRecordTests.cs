using TactIQ.Application.Live;
using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>What the manager's decisive moments leave behind (docs/decisions.md, Q33).</summary>
public class MomentRecordTests
{
    private static string Stats(MomentTally? tally) => MatchStatisticsStore.Write(
        new MatchStatistics(new TeamStatLine(), new TeamStatLine(), [], null, tally))!;

    [Fact]
    public void TheManWhoScoredFeelsBetterAndTheManWhoMissedWorse()
    {
        var scorer = new Player { Id = Guid.NewGuid(), Morale = 60, Form = 6.5 };
        var misser = new Player { Id = Guid.NewGuid(), Morale = 60, Form = 6.5 };
        var keeper = new Player { Id = Guid.NewGuid(), Morale = 99, Form = 9.95 };

        MomentAftermath.Apply([scorer, misser, keeper],
        [
            new MomentMark(scorer.Id, Good: true),
            new MomentMark(misser.Id, Good: false),
            new MomentMark(keeper.Id, Good: true),
        ]);

        Assert.Equal(60 + MomentAftermath.MoraleStep, scorer.Morale);
        Assert.Equal(6.5 + MomentAftermath.FormStep, scorer.Form, 3);
        Assert.Equal(60 - MomentAftermath.MoraleStep, misser.Morale);
        Assert.Equal(6.5 - MomentAftermath.FormStep, misser.Form, 3);

        // Never past the top of either scale.
        Assert.Equal(100, keeper.Morale);
        Assert.Equal(10.0, keeper.Form, 3);
    }

    [Fact]
    public void OnlyTheMomentsHePlayedHimselfMarkAPlayer()
    {
        var home = TestTeamFactory.CreateWithBench("Home", 80);
        var away = TestTeamFactory.CreateWithBench("Away", 70);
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
        var session = new LiveMatchSession(match, home.Id, TacticalStyle.Balanced, "4-4-2", 1,
            new MatchEngine(new Random(21)), decisiveMoments: true);

        var answered = 0;
        var seen = 0;
        while (session.Status != LiveMatchStatus.Finished)
        {
            if (session.Status != LiveMatchStatus.Moment)
            {
                session.TickOn();
                continue;
            }

            // Every other moment he plays; the rest he lets run out.
            var moment = session.Snapshot().Moment!;
            if (seen++ % 2 == 0)
            {
                var answer = moment.Kind is MomentKind.PenaltyAgainst
                    ? new MomentAnswer(Dive: DiveZone.BottomLeft)
                    : new MomentAnswer(0.7, 0.6, MomentRules.PowerTarget);
                session.TryAnswer(answer, out _, out _);
                answered++;
            }
            else
                session.SettleMomentIfDue(DateTime.MaxValue, out _);
        }

        var tally = session.MomentTally!;
        Assert.True(tally.Taken + tally.Faced > answered, "the test needs some moments left to run out");
        Assert.Equal(answered, session.MomentMarks.Count);
        Assert.Equal(home.Id, tally.TeamId);
    }

    [Fact]
    public void TheSeasonRecordAddsUpTheClubsMatchesAndLeavesTheRest()
    {
        var club = Guid.NewGuid();
        var other = Guid.NewGuid();

        MomentSource Source(int week, Guid home, string? json) =>
            new(Guid.NewGuid(), week, 6, home, home == club ? "Bizim" : "Onlar", home == club ? "Onlar" : "Bizim", json);

        var record = MomentRecord.Of(club,
        [
            Source(3, club, Stats(new MomentTally(club, Taken: 3, Scored: 2, Faced: 1, Saved: 0))),
            Source(1, other, Stats(new MomentTally(club, Taken: 1, Scored: 1, Faced: 2, Saved: 1))),
            Source(2, club, Stats(null)),                       // moments off
            Source(4, club, null),                              // simulated
            Source(5, club, Stats(new MomentTally(club, 0, 0, 0, 0))), // none came
        ]);

        Assert.Equal(2, record.Matches);
        Assert.Equal(4, record.Taken);
        Assert.Equal(3, record.Scored);
        Assert.Equal(3, record.Faced);
        Assert.Equal(1, record.Saved);
        Assert.Equal(0.75, record.ScoredShare);
        Assert.Equal(0.333, record.SavedShare);

        Assert.Equal([1, 3], record.ByMatch.Select(m => m.Week));
        Assert.False(record.ByMatch[0].Home);
        Assert.Equal("Onlar", record.ByMatch[0].Opponent);
    }

    [Fact]
    public void AMatchsTallyIsKeptWithItsStatistics()
    {
        var club = Guid.NewGuid();
        var read = MatchStatisticsStore.Read(Stats(new MomentTally(club, 2, 1, 1, 1)));

        Assert.Equal(new MomentTally(club, 2, 1, 1, 1), read!.Moments);
        Assert.Null(MatchStatisticsStore.Read(Stats(null))!.Moments);
    }
}
