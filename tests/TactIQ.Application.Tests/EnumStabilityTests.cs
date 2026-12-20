using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// These enums are stored as integers. A value that moves silently rewrites
/// every saved row that held it.
/// </summary>
public class EnumStabilityTests
{
    [Fact]
    public void StoredEnumValuesNeverMove()
    {
        Assert.Equal(1, (int)CompetitionKind.ChampionsLeague);
        Assert.Equal(3, (int)CompetitionKind.EuropaLeague);
        Assert.Equal(4, (int)CompetitionKind.ConferenceLeague);
        Assert.Equal(0, (int)CupRound.GroupStage);
        Assert.Equal(4, (int)CupRound.Final);
        Assert.Equal(5, (int)CupRound.LeaguePhase);
        Assert.Equal(6, (int)CupRound.KnockoutPlayoff);
    }

    [Fact]
    public void AMatchIsPlayedAtTheWeekendUnlessToldOtherwise() =>
        Assert.Equal(6, new Match().Day);
}
