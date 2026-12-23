using TactIQ.Application.Careers;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>A club the manager leaves goes back to the computer's way of running it.</summary>
public class HandBackTests
{
    [Fact]
    public void ADismissedManagersTrainingTakersAndCaptainAreUndone()
    {
        var club = TestTeamFactory.CreateWithBench("Old", 75);
        var star = club.Players[0];
        club.Training = InstructionLevel.High;
        club.CornerTakerId = club.FreeKickTakerId = club.PenaltyTakerId = club.CaptainId = star.Id;
        var season = new Season { Id = Guid.NewGuid(), UserTeamId = club.Id, GameMode = GameMode.ManagerMode };

        Board.Dismiss(season, club);

        Assert.Equal(InstructionLevel.Normal, club.Training);
        Assert.Null(club.CornerTakerId);
        Assert.Null(club.FreeKickTakerId);
        Assert.Null(club.PenaltyTakerId);
        Assert.Null(club.CaptainId);
        Assert.Equal("Old", season.SackedBy);
    }
}
