using TactIQ.Application.Careers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// The manager's record, spell by spell: each match counts for the club he
/// was in charge of that week, and a year's results outlive its matches.
/// </summary>
public class ManagerCareerTests
{
    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Second = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();

    [Fact]
    public void ASpellCountsOnlyTheWeeksHeWasInCharge()
    {
        var season = new Season { Year = 1, CurrentWeek = 0 };
        ManagerCareer.Start(season, new Team { Id = First, Name = "First" });
        season.CurrentWeek = 10;
        ManagerCareer.End(season);
        season.CurrentWeek = 12;
        ManagerCareer.Start(season, new Team { Id = Second, Name = "Second" });

        var spells = ManagerCareer.Read(season);
        Assert.Equal(2, spells.Count);
        Assert.Equal((1, 1, 1, 10), (spells[0].FromYear, spells[0].FromWeek, spells[0].ToYear, spells[0].ToWeek));
        Assert.Equal((1, 13), (spells[1].FromYear, spells[1].FromWeek));
        Assert.Null(spells[1].ToYear);

        var results = new[]
        {
            new ManagerCareer.Result(First, Other, 2, 0, Week: 3),
            new ManagerCareer.Result(Other, First, 1, 1, Week: 10),
            new ManagerCareer.Result(First, Other, 0, 3, Week: 11),   // after he left
            new ManagerCareer.Result(Second, Other, 0, 2, Week: 12),  // before he came
            new ManagerCareer.Result(Other, Second, 0, 4, Week: 20),
        };
        foreach (var spell in spells)
            ManagerCareer.Count(spell, 1, results);

        Assert.Equal((2, 1, 1, 0, 3, 1), (spells[0].Played, spells[0].Won, spells[0].Drawn, spells[0].Lost, spells[0].GoalsFor, spells[0].GoalsAgainst));
        Assert.Equal((1, 1, 0, 0, 4, 0), (spells[1].Played, spells[1].Won, spells[1].Drawn, spells[1].Lost, spells[1].GoalsFor, spells[1].GoalsAgainst));
    }

    [Fact]
    public void AClubLeftBeforeAWeekWasPlayedLeavesNoSpell()
    {
        var season = new Season { Year = 1, CurrentWeek = 0 };
        ManagerCareer.Start(season, new Team { Id = First, Name = "Opened With" });
        ManagerCareer.Start(season, new Team { Id = Second, Name = "Chosen" });

        var spell = Assert.Single(ManagerCareer.Read(season));
        Assert.Equal("Chosen", spell.TeamName);
    }

    [Fact]
    public void AnOpenSpellRunsOnIntoLaterYears()
    {
        var spell = new ManagerCareer.Spell { TeamId = First, FromYear = 1, FromWeek = 30 };

        Assert.False(ManagerCareer.Covers(spell, 1, 29));
        Assert.True(ManagerCareer.Covers(spell, 1, 30));
        Assert.True(ManagerCareer.Covers(spell, 3, 1));

        spell.ToYear = 2;
        spell.ToWeek = 5;
        Assert.True(ManagerCareer.Covers(spell, 2, 5));
        Assert.False(ManagerCareer.Covers(spell, 2, 6));
        Assert.False(ManagerCareer.Covers(spell, 3, 1));
    }

    [Fact]
    public async Task TheRolloverKeepsTheYearsResultsAndASaveWithoutSpellsGetsOne()
    {
        using var world = new CareerWorld();
        Assert.Null(world.Season.ManagerSpellsJson);

        await world.Service.AdvanceAsync(CareerWorld.UserId, world.Season.Id);

        // Four clubs, home and away: six matches, all won by the strongest club.
        var spell = Assert.Single(ManagerCareer.Read(world.Season));
        Assert.Equal(world.Clubs[0].Id, spell.TeamId);
        Assert.Equal((6, 6, 0, 0, 12, 0), (spell.Played, spell.Won, spell.Drawn, spell.Lost, spell.GoalsFor, spell.GoalsAgainst));

        // The old year's matches are gone; the career page still has them.
        var career = await world.Service.GetAsync(CareerWorld.UserId, world.Season.Id);
        var shown = Assert.Single(career.Spells!);
        Assert.Equal((world.Clubs[0].Name, 1, (int?)null, 6, 6), (shown.TeamName, shown.FromYear, shown.ToYear, shown.Played, shown.Won));
    }
}
