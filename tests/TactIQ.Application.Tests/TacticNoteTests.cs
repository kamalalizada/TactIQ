using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

public class TacticNoteTests
{
    [Fact]
    public void ASideChasingTheGameSaysWhatItChanged()
    {
        var before = new TeamInstructions();
        var after = new TeamInstructions
        {
            Pressing = InstructionLevel.High, Tempo = InstructionLevel.High, DefensiveLine = InstructionLevel.High
        };

        var note = TacticNote.Describe("Arsenal", TacticalStyle.Balanced, TacticalStyle.Attacking, before, after);

        Assert.Equal("Taktika (Arsenal): hücuma keçdi; presinqi artırdı, tempi artırdı, müdafiə xəttini qaldırdı.", note);
    }

    [Fact]
    public void ASideProtectingALeadSlowsItDown()
    {
        var before = new TeamInstructions { Pressing = InstructionLevel.High };
        var after = new TeamInstructions { Tempo = InstructionLevel.Low, DefensiveLine = InstructionLevel.Low };

        var note = TacticNote.Describe("Inter", TacticalStyle.Balanced, TacticalStyle.Defensive, before, after);

        Assert.Equal(
            "Taktika (Inter): geri çəkilib hesabı qorumağa keçdi; presinqi adi səviyyəyə qaytardı, tempi saldı, müdafiə xəttini geri çəkdi.",
            note);
    }

    [Fact]
    public void NothingChangedIsNothingToSay() =>
        Assert.Null(TacticNote.Describe("X", TacticalStyle.Balanced, TacticalStyle.Balanced, new TeamInstructions(), new TeamInstructions()));

    [Fact]
    public void AComputerManagerChangingCourseDuringAMatchIsInTheFeed()
    {
        var engine = new MatchEngine(new Random(9));
        var notes = new List<SimulatedEvent>();
        for (var i = 0; i < 40; i++)
        {
            var result = engine.SimulateInstant(
                TestTeamFactory.CreateWithBench("Strong", 82), TestTeamFactory.CreateWithBench("Weak", 70));
            notes.AddRange(result.Events.Where(e => e.EventType == MatchEventType.TacticChange));
        }

        Assert.NotEmpty(notes);
        Assert.All(notes, e =>
        {
            Assert.Null(e.PlayerId);
            Assert.True(e.Minute > 1);
            Assert.StartsWith("Taktika (", e.Description);
        });
    }
}
