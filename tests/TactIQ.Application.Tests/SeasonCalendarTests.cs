using TactIQ.Application.Europe;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class SeasonCalendarTests
{
    [Fact]
    public void TheRestBetweenPlayingDaysAddsUpToAWeek()
    {
        var days = SeasonCalendar.EuropeDays.Append(SeasonCalendar.LeagueDay);

        Assert.Equal(7, days.Sum(SeasonCalendar.RestDaysBefore));
    }

    [Fact]
    public void TheChampionsLeagueTakesTwoNightsAndTheOthersOne()
    {
        Assert.Equal([2, 3], SeasonCalendar.DaysOf(CompetitionKind.ChampionsLeague));
        Assert.Equal([4], SeasonCalendar.DaysOf(CompetitionKind.EuropaLeague));
        Assert.Equal([4], SeasonCalendar.DaysOf(CompetitionKind.ConferenceLeague));
    }

    [Theory]
    [InlineData(34)]
    [InlineData(38)]
    public void TheLeaguePhaseIsOverBeforeTheKnockoutsBegin(int seasonLength)
    {
        var lastMatchday = SeasonCalendar.LeaguePhaseWeek(SeasonCalendar.MaxMatchdays);
        var (playoffFirstLeg, _) = SeasonCalendar.KnockoutWeeks(CupRound.KnockoutPlayoff, seasonLength);

        Assert.True(lastMatchday < playoffFirstLeg);
    }

    [Fact]
    public void TheFinalIsPlayedInTheSeasonsLastWeek()
    {
        Assert.Equal((38, (int?)null), SeasonCalendar.KnockoutWeeks(CupRound.Final, 38));
        Assert.Equal((18, (int?)19), SeasonCalendar.KnockoutWeeks(CupRound.KnockoutPlayoff, 34));
    }

    [Theory]
    [InlineData(34)]
    [InlineData(38)]
    public void EachKnockoutRoundFollowsTheOneBefore(int seasonLength)
    {
        CupRound[] order =
            [CupRound.KnockoutPlayoff, CupRound.RoundOf16, CupRound.QuarterFinal, CupRound.SemiFinal, CupRound.Final];

        var weeks = order
            .Select(r => SeasonCalendar.KnockoutWeeks(r, seasonLength))
            .SelectMany(w => w.SecondLeg is { } second ? new[] { w.FirstLeg, second } : [w.FirstLeg])
            .ToList();

        Assert.Equal(weeks.OrderBy(w => w), weeks);
        Assert.Equal(weeks.Count, weeks.Distinct().Count());
    }
}
