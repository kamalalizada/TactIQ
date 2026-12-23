using TactIQ.Application.Simulation;
using TactIQ.Domain.Entities;
using TactIQ.Domain.Enums;

namespace TactIQ.Application.Tests;

/// <summary>
/// Form follows a player's ratings, morale follows results, performances and
/// time on the bench, and both really change how he plays.
/// </summary>
public class PlayerSpiritTests
{
    private static Match MatchBetween(Team home, Team away, int homeGoals, int awayGoals) => new()
    {
        Id = Guid.NewGuid(),
        HomeTeam = home,
        AwayTeam = away,
        HomeTeamId = home.Id,
        AwayTeamId = away.Id,
        HomeGoals = homeGoals,
        AwayGoals = awayGoals
    };

    private static PlayerAftermath Played(Player p, double? rating) =>
        new(p.Id, 80, false, false, 0, Minutes: 90, Rating: rating);

    [Fact]
    public void FormIsAWeightedMeanOfRecentRatings()
    {
        Assert.Equal(7.1, PlayerSpirit.NextForm(6.5, 8.5), 2);

        // Five poor matches in a row and the player is plainly out of form.
        var form = PlayerSpirit.NeutralForm;
        for (var i = 0; i < 5; i++)
            form = PlayerSpirit.NextForm(form, 5.5);
        Assert.True(form < PlayerSpirit.PoorForm);
    }

    [Fact]
    public void AMatchMovesTheFormAndMoraleOfEveryoneInTheSquad()
    {
        var home = TestTeamFactory.CreateWithBench("H", 78);
        var away = TestTeamFactory.CreateWithBench("A", 78);

        var scorer = home.Players.First(p => p.IsStarter && p.Position == Position.FWD);
        var benchedStar = home.Players.First(p => p.IsStarter && p.Position == Position.MID);
        var injured = home.Players.First(p => p.IsStarter && p.Position == Position.DEF);
        injured.MatchesInjured = 2;
        var reserveKeeper = home.Players.First(p => !p.IsStarter && p.Position == Position.GK);
        var loser = away.Players.First(p => p.IsStarter && p.Position == Position.FWD);
        // The away captain sat this one out, so the defeat is felt in full.
        away.CaptainId = away.Players.First(p => !p.IsStarter && p.Position == Position.GK).Id;

        var aftermath = home.Players.Concat(away.Players)
            .Where(p => p.IsStarter && p != benchedStar && p != injured)
            .Select(p => Played(p, p == scorer ? 8.0 : p == loser ? 5.5 : 6.5))
            .ToList();

        SquadAftermath.Apply(MatchBetween(home, away, 2, 0), aftermath);

        // A win and a fine game: +3 for the result, +6 for the rating.
        Assert.Equal(74, scorer.Morale);
        Assert.Equal(6.95, scorer.Form, 2);
        // A defeat and a poor game: −3 and −4.
        Assert.Equal(58, loser.Morale);
        Assert.Equal(6.2, loser.Form, 2);
        // One of the best eleven, fit, and left out.
        Assert.Equal(61, benchedStar.Morale);
        Assert.Equal(PlayerSpirit.NeutralForm, benchedStar.Form);
        // Nobody expected an injured player or a second keeper to play.
        Assert.Equal(65, injured.Morale);
        Assert.Equal(65, reserveKeeper.Morale);
    }

    [Fact]
    public void MoraleSettlesBackEachWeekAndHalfwayEachSeason()
    {
        var player = new Player { Morale = 45 };
        SquadAftermath.TickWeek([player]);
        Assert.Equal(47, player.Morale);

        var (form, morale) = PlayerSpirit.NewSeason(95);
        Assert.Equal(PlayerSpirit.NeutralForm, form);
        Assert.Equal(80, morale);
    }

    [Fact]
    public void TheEffectIsSmallAndNothingAtTheNeutralMark()
    {
        Assert.Equal(1.0, PlayerSpirit.Factor(6.5, 65), 6);
        Assert.Equal(1.05, PlayerSpirit.Factor(10, 100), 6);
        Assert.Equal(0.95, PlayerSpirit.Factor(1, 0), 6);

        var player = new Player { Shooting = 80, Form = 8.0, Morale = 90 }.Shaped(80);
        player.Form = 8.0;
        player.Morale = 90;
        Assert.True(new MatchPlayer(player).Shooting > new MatchPlayer(new Player().Shaped(80)).Shooting);
    }

    [Fact]
    public void ASideInFormAndHappyBeatsTheSameSideOutOfIt()
    {
        var engine = new MatchEngine(new Random(11));
        int wins = 0, losses = 0, goalsFor = 0, goalsAgainst = 0;

        for (var i = 0; i < 400; i++)
        {
            var happy = TestTeamFactory.CreateWithBench("H", 78);
            var gloomy = TestTeamFactory.CreateWithBench("G", 78);
            foreach (var p in happy.Players) { p.Form = 7.8; p.Morale = 90; }
            foreach (var p in gloomy.Players) { p.Form = 5.4; p.Morale = 40; }

            // Each side at home half the time, so home advantage cancels out.
            var result = i % 2 == 0 ? engine.SimulateInstant(happy, gloomy) : engine.SimulateInstant(gloomy, happy);
            var (mine, theirs) = i % 2 == 0 ? (result.HomeGoals, result.AwayGoals) : (result.AwayGoals, result.HomeGoals);

            goalsFor += mine;
            goalsAgainst += theirs;
            if (mine > theirs) wins++;
            else if (mine < theirs) losses++;
        }

        Assert.True(wins > losses * 1.3, $"wins {wins}, losses {losses}");
        Assert.True(goalsFor > goalsAgainst * 1.15, $"goals {goalsFor}–{goalsAgainst}");
        // Ability still decides most matches: the gloomy side is not crushed.
        Assert.True(losses > 400 / 6, $"losses {losses}");
    }

    [Fact]
    public void TheComputerDropsAStarterOutOfFormForADeputyInIt()
    {
        var team = TestTeamFactory.CreateWithBench("H", 78);
        var striker = team.Players.First(p => p.IsStarter && p.Role == PlayerRole.ST);
        var deputy = team.Players.First(p => !p.IsStarter && p.Role == PlayerRole.ST);
        striker.Form = 5.2;
        deputy.Form = 7.4;

        var side = new MatchEngine(new Random(1)).CreateSide(team, true, TacticalStyle.Balanced);
        AiManager.Rotate(side);

        Assert.DoesNotContain(side.OnPitch, p => p.Id == striker.Id);
        Assert.Contains(side.OnPitch, p => p.Id == deputy.Id);
    }
}
