using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Europe;
using TactIQ.Application.Playoffs;
using TactIQ.Application.Simulation;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;
using Xunit;

namespace TactIQ.Application.Tests;

/// <summary>
/// A second division's top two go up outright; its next four play single
/// matches for the third place after the leagues end.
/// </summary>
public class PlayoffTests
{
    private static readonly Guid[] Table = Enumerable.Range(0, 8).Select(_ => Guid.NewGuid()).ToArray();

    [Fact]
    public void TheFourAfterTheTopTwoPlayAndASecondTeamIsLeftOut()
    {
        Assert.Equal(Table[2..6], PromotionPlayoff.Seeds(Table, _ => true));
        Assert.Equal([Table[2], Table[4], Table[5], Table[6]], PromotionPlayoff.Seeds(Table, id => id != Table[3]));
    }

    [Fact]
    public void ThirdMeetsSixthAndFourthMeetsFifthAtTheBetterPlacedClub()
    {
        var league = new Competition { Id = Guid.NewGuid(), Name = "Championship", Country = "England", Division = 2 };
        var seeds = Table[2..6];

        var playoff = PromotionPlayoff.Create(Guid.NewGuid(), league, seeds, seasonLength: 48)!;

        Assert.Equal(CompetitionKind.PromotionPlayoff, playoff.Kind);
        Assert.Equal("Championship pley-off", playoff.Name);
        Assert.Equal(2, playoff.Division);
        Assert.All(playoff.Matches, m => Assert.Equal((CupRound.SemiFinal, 47, SeasonCalendar.LeagueDay), (m.Round!.Value, m.WeekNumber, m.Day)));
        Assert.Contains(playoff.Matches, m => (m.HomeTeamId, m.AwayTeamId) == (seeds[0], seeds[3]));
        Assert.Contains(playoff.Matches, m => (m.HomeTeamId, m.AwayTeamId) == (seeds[1], seeds[2]));
        Assert.Equal(seeds, PromotionPlayoff.SeedsOf(playoff.Matches));
        // Each match is a one-leg tie, so a level score is settled on penalties.
        Assert.Equal(2, playoff.Matches.Select(m => m.TieId).OfType<Guid>().Distinct().Count());

        // The final is at the better-placed winner, in the last week.
        var final = PromotionPlayoff.Final(playoff, seeds, seeds[2], seeds[0], seasonLength: 48);
        Assert.Equal((seeds[0], seeds[2], 48, CupRound.Final), (final.HomeTeamId, final.AwayTeamId, final.WeekNumber, final.Round!.Value));
        Assert.NotNull(final.TieId);

        // Too few that may go up: no play-off.
        Assert.Null(PromotionPlayoff.Create(Guid.NewGuid(), league, seeds[..3], 48));
    }

    [Fact]
    public void ThePlayoffWinnerTakesTheThirdPlace()
    {
        var top = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();

        var (down, up) = Promotion.Pick(top, Table, _ => true, playoffWinner: Table[5]);

        Assert.Equal([Table[0], Table[1], Table[5]], up);
        Assert.Equal(top[3..], down);
    }

    [Fact]
    public async Task APlayoffIsDrawnWhenTheLeagueEndsPlayedAfterItAndItsWinnerGoesUp()
    {
        using var world = new CareerWorld(clubCount: 6);
        await PromotionTests.AddSecondDivisionAsync(world, reserveAt: 3, count: 8);
        var service = new PlayoffService(world.Db, new MatchEngine(new Random(3)), new StandingsCalculator());

        await service.DrawAsync(world.Season);
        await service.DrawAsync(world.Season);

        var playoff = await world.Db.Competitions.Include(c => c.Matches).Include(c => c.Entries)
            .SingleAsync(c => c.Kind == CompetitionKind.PromotionPlayoff);
        var names = await world.Db.Teams.ToDictionaryAsync(t => t.Id, t => t.Name);

        // Alt 3 is a second team: Alt 2, 4, 5 and 6 play. Six and eight clubs: 14 league weeks, then two.
        Assert.Equal(["Alt 2", "Alt 4", "Alt 5", "Alt 6"], playoff.Entries.Select(e => names[e.TeamId]).Order());
        Assert.All(playoff.Matches, m => Assert.Equal(15, m.WeekNumber));

        await service.PlayDayAsync(world.Season, 15, SeasonCalendar.LeagueDay, includeUserMatch: true);
        var final = await world.Db.Matches.SingleAsync(m => m.CompetitionId == playoff.Id && m.Round == CupRound.Final);
        Assert.Equal(16, final.WeekNumber);
        Assert.False(final.IsPlayed);

        await service.PlayDayAsync(world.Season, 16, SeasonCalendar.LeagueDay, includeUserMatch: true);
        var winner = (await world.Db.Competitions.AsNoTracking().SingleAsync(c => c.Id == playoff.Id)).WinnerTeamId;
        Assert.NotNull(winner);

        var summary = await world.Rollover.AdvanceAsync(world.Season, new Random(1), default);
        var up = summary.Moves!.Where(m => m.Up).Select(m => m.TeamName).Order().ToList();
        Assert.Equal(new[] { "Alt 0", "Alt 1", names[winner.Value] }.Order(), up);
    }
}
