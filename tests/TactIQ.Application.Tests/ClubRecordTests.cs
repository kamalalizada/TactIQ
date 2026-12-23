using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Careers;
using TactIQ.Application.Standings;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// A club's records: kept through the rollover that clears the matches, and
/// broken by the season being played as soon as it beats them.
/// </summary>
public class ClubRecordTests
{
    private static readonly Guid Us = Guid.NewGuid();
    private static readonly Guid Them = Guid.NewGuid();

    private static ClubRecordBook.Played Game(bool home, int ours, int theirs) => home
        ? new(Us, "Us", Them, "Them", ours, theirs)
        : new(Them, "Them", Us, "Us", theirs, ours);

    [Fact]
    public void TheWidestWinAndHeaviestDefeatAreFoundAndDrawsAreNeither()
    {
        var (win, defeat) = ClubRecordBook.Extremes(Us,
        [
            Game(true, 3, 1), Game(false, 4, 2), Game(true, 5, 5),
            Game(false, 0, 3), Game(true, 1, 4)
        ], year: 2);

        // 4–2 away beats 3–1 at home: the same margin, more goals.
        Assert.Equal(new ClubRecordBook.Score(4, 2, "Them", 2), win);
        Assert.Equal(new ClubRecordBook.Score(1, 4, "Them", 2), defeat);

        var (none, _) = ClubRecordBook.Extremes(Us, [Game(true, 1, 1)], 1);
        Assert.Null(none);
    }

    [Fact]
    public void ARecordIsOnlyReplacedByOneThatBeatsIt()
    {
        var records = new ClubRecords();
        ClubRecordBook.Note(records, new(3, 0, "A", 1), new(0, 2, "B", 1), new("Striker", 20, 1));
        ClubRecordBook.Note(records, new(2, 0, "C", 2), new(1, 4, "D", 2), new("Other", 20, 2));

        Assert.Equal((3, 0, "A", 1), (records.BiggestWinFor, records.BiggestWinAgainst, records.BiggestWinOpponent, records.BiggestWinYear));
        Assert.Equal((1, 4, "D", 2), (records.HeaviestDefeatFor, records.HeaviestDefeatAgainst, records.HeaviestDefeatOpponent, records.HeaviestDefeatYear));
        Assert.Equal(("Striker", 20, 1), (records.TopScorerName, records.TopScorerGoals, records.TopScorerYear));
    }

    [Fact]
    public async Task TheRolloverKeepsTheRecordsTheClosingSeasonSet()
    {
        using var world = new CareerWorld();
        var best = world.Clubs[0];
        var worst = world.Clubs[^1];
        var striker = best.Players.First(p => p.Position == Position.FWD);
        var match = await world.Db.Matches.FirstAsync(m => m.HomeTeamId == best.Id);
        for (var i = 0; i < 2; i++)
            world.Db.MatchEvents.Add(new MatchEvent
            {
                MatchId = match.Id, TeamId = best.Id, PlayerId = striker.Id,
                EventType = MatchEventType.Goal, Minute = 10 + i
            });
        await world.Db.SaveChangesAsync();

        await world.Service.AdvanceAsync(CareerWorld.UserId, world.Season.Id);

        var clubs = await world.Db.Teams.AsNoTracking().ToDictionaryAsync(t => t.Id);
        Assert.Equal((2, 0, 1), (clubs[best.Id].Records.BiggestWinFor, clubs[best.Id].Records.BiggestWinAgainst, clubs[best.Id].Records.BiggestWinYear));
        Assert.Equal(0, clubs[best.Id].Records.HeaviestDefeatYear);
        Assert.Equal((0, 2, 1), (clubs[worst.Id].Records.HeaviestDefeatFor, clubs[worst.Id].Records.HeaviestDefeatAgainst, clubs[worst.Id].Records.HeaviestDefeatYear));
        Assert.Equal((striker.Name, 2, 1), (clubs[best.Id].Records.TopScorerName, clubs[best.Id].Records.TopScorerGoals, clubs[best.Id].Records.TopScorerYear));
    }

    [Fact]
    public async Task TheOfficeSetsThisSeasonAgainstTheRecordsAndReadsTheFees()
    {
        using var world = new CareerWorld();
        var us = world.Clubs[0];
        var them = world.Clubs[1];
        us.Records.BiggestWinFor = 3;
        us.Records.BiggestWinAgainst = 0;
        us.Records.BiggestWinOpponent = "Old Rival";
        us.Records.BiggestWinYear = 0 + 1;
        world.Season.Year = 2;
        world.Db.Matches.Add(new Match
        {
            Id = Guid.NewGuid(), CompetitionId = world.League.Id, WeekNumber = 40, Day = 6,
            HomeTeamId = us.Id, AwayTeamId = them.Id, HomeGoals = 5, AwayGoals = 0, IsPlayed = true
        });
        world.Db.Transfers.AddRange(
            Fee("Bought Cheap", them, us, 5_000_000m, 1),
            Fee("Bought Dear", them, us, 30_000_000m, 2),
            Fee("Loaned", them, us, 50_000_000m, 2, loan: true),
            Fee("Sold", us, them, 12_000_000m, 1));
        await world.Db.SaveChangesAsync();

        var records = await new ClubOfficeService(world.Db, new StandingsCalculator())
            .RecordsAsync(CareerWorld.UserId, world.Season.Id);

        Assert.Equal(new MatchRecordDto(5, 0, them.Name, 2), records.BiggestWin);
        Assert.Equal(new TransferRecordDto("Bought Dear", them.Name, 30_000_000m, 2), records.RecordSigning);
        Assert.Equal(new TransferRecordDto("Sold", them.Name, 12_000_000m, 1), records.RecordSale);

        Transfer Fee(string name, Team from, Team to, decimal amount, int year, bool loan = false) => new()
        {
            Id = Guid.NewGuid(), SeasonId = world.Season.Id, PlayerId = Guid.NewGuid(), PlayerName = name,
            FromTeamId = from.Id, FromTeamName = from.Name, ToTeamId = to.Id, ToTeamName = to.Name,
            Amount = amount, Year = year, IsLoan = loan, CompletedAt = DateTime.UtcNow
        };
    }
}
