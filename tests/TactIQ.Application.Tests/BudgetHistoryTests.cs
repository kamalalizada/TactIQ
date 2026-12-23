using TactIQ.Application.Finances;
using TactIQ.Domain.Entities;

namespace TactIQ.Application.Tests;

public class BudgetHistoryTests
{
    private static Season NewSeason() => new() { Id = Guid.NewGuid(), UserId = "u", Name = "s" };

    [Fact]
    public void EachWeeksClosingBudgetIsKeptInOrder()
    {
        var season = NewSeason();
        var club = new Team { Id = Guid.NewGuid(), Name = "Mine", Budget = 50_000_000m };

        BudgetHistory.Record(season, club, 2);
        club.Budget = 48_500_000m;
        BudgetHistory.Record(season, club, 1);
        club.Budget = 47_000_000m;
        BudgetHistory.Record(season, club, 2);

        var points = BudgetHistory.Of(season, club.Id);
        Assert.Equal([1, 2], points.Select(p => p.Week));
        // A week noted twice keeps the later figure.
        Assert.Equal([48_500_000m, 47_000_000m], points.Select(p => p.Budget));
    }

    [Fact]
    public void AManagerWhoChangesClubsSeesOnlyHisNewClubsWeeks()
    {
        var season = NewSeason();
        var old = new Team { Id = Guid.NewGuid(), Name = "Old", Budget = 10_000_000m };
        var now = new Team { Id = Guid.NewGuid(), Name = "New", Budget = 30_000_000m };

        BudgetHistory.Record(season, old, 1);
        BudgetHistory.Record(season, old, 2);
        BudgetHistory.Record(season, now, 3);

        Assert.Equal([3], BudgetHistory.Of(season, now.Id).Select(p => p.Week));
        Assert.Equal(2, BudgetHistory.Of(season, old.Id).Count);
    }

    [Fact]
    public void ANewYearStartsAFreshChartAndBadDataReadsAsNone()
    {
        var season = NewSeason();
        var club = new Team { Id = Guid.NewGuid(), Name = "Mine", Budget = 1m };
        BudgetHistory.Record(season, club, 1);

        BudgetHistory.Clear(season);
        Assert.Empty(BudgetHistory.Read(season));

        season.BudgetHistoryJson = "not json";
        Assert.Empty(BudgetHistory.Read(season));
    }
}
