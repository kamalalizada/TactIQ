using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.Matches;
using TactIQ.Application.Seasons;
using TactIQ.Application.Statistics;
using TactIQ.Infrastructure.Identity;

namespace TactIQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api/seasons")]
public class SeasonsController(
    ISeasonService seasons, IMatchDetailService matchDetails, IPlayerSeasonService playerSeasons) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    /// <summary>Starts a save: three domestic leagues, every club, full squads.</summary>
    [HttpPost]
    public async Task<ActionResult<SeasonSummaryDto>> Create(CreateSeasonRequest request, CancellationToken ct)
    {
        // One career each: every save copies all the clubs and players, and the
        // free database has to hold every guest's.
        if (User.HasClaim(AuthService.GuestClaim, "true") && (await seasons.ListAsync(UserId, ct)).Count > 0)
        {
            throw new InvalidOperationException(
                "Qonaq hesabında yalnız bir karyera ola bilər.");
        }

        var season = await seasons.CreateAsync(UserId, request, ct);
        return CreatedAtAction(nameof(Get), new { seasonId = season.Id }, season);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SeasonSummaryDto>>> List(CancellationToken ct) =>
        Ok(await seasons.ListAsync(UserId, ct));

    [HttpGet("{seasonId:guid}")]
    public async Task<ActionResult<SeasonSummaryDto>> Get(Guid seasonId, CancellationToken ct)
    {
        var season = await seasons.GetAsync(UserId, seasonId, ct);
        return season is null ? NotFound() : Ok(season);
    }

    /// <summary>Every club in the save, optionally narrowed to one country.</summary>
    [HttpGet("{seasonId:guid}/teams")]
    public async Task<ActionResult<IReadOnlyList<TeamDto>>> Teams(
        Guid seasonId,
        [FromQuery] string? country,
        CancellationToken ct) =>
        Ok(await seasons.GetTeamsAsync(UserId, seasonId, country, ct));

    /// <summary>Picks the club the manager runs, before the season kicks off.</summary>
    [HttpPatch("{seasonId:guid}/user-team")]
    public async Task<ActionResult<SeasonSummaryDto>> SetUserTeam(
        Guid seasonId,
        SetUserTeamRequest request,
        CancellationToken ct) =>
        Ok(await seasons.SetUserTeamAsync(UserId, seasonId, request.TeamId, ct));

    /// <summary>Sets the managed club's standing instructions.</summary>
    [HttpPatch("{seasonId:guid}/instructions")]
    public async Task<ActionResult<TeamDto>> SetInstructions(
        Guid seasonId,
        TeamInstructionsDto request,
        CancellationToken ct) =>
        Ok(await seasons.SetInstructionsAsync(UserId, seasonId, request, ct));

    /// <summary>Sets how hard the managed club trains.</summary>
    [HttpPatch("{seasonId:guid}/training")]
    public async Task<ActionResult<TeamDto>> SetTraining(
        Guid seasonId,
        SetTrainingRequest request,
        CancellationToken ct) =>
        Ok(await seasons.SetTrainingAsync(UserId, seasonId, request.Level, ct));

    /// <summary>Hands the managed club's armband to one of its players.</summary>
    [HttpPatch("{seasonId:guid}/captain")]
    public async Task<ActionResult<TeamDto>> SetCaptain(Guid seasonId, SetCaptainRequest request, CancellationToken ct) =>
        Ok(await seasons.SetCaptainAsync(UserId, seasonId, request.PlayerId, ct));

    /// <summary>Names the managed club's corner, free-kick and penalty takers.</summary>
    [HttpPatch("{seasonId:guid}/set-pieces")]
    public async Task<ActionResult<TeamDto>> SetSetPieceTakers(
        Guid seasonId,
        SetPieceTakersRequest request,
        CancellationToken ct) =>
        Ok(await seasons.SetSetPieceTakersAsync(UserId, seasonId, request, ct));

    /// <summary>Sets the managed club's formation and starting eleven.</summary>
    [HttpPatch("{seasonId:guid}/lineup")]
    public async Task<ActionResult<TeamDto>> SetLineup(
        Guid seasonId,
        SetLineupRequest request,
        CancellationToken ct) =>
        Ok(await seasons.SetLineupAsync(UserId, seasonId, request.Formation, request.Starters, ct));

    /// <summary>
    /// Finds clubs and players by name, for the search box in the header.
    /// Two characters are enough; a single letter matches too much to help.
    /// </summary>
    [HttpGet("{seasonId:guid}/search")]
    public async Task<ActionResult<SearchResultDto>> Search(
        Guid seasonId, [FromQuery] string q, CancellationToken ct) =>
        Ok(await seasons.SearchAsync(UserId, seasonId, q ?? string.Empty, ct));

    [HttpGet("{seasonId:guid}/statistics")]
    public async Task<ActionResult<LeagueStatisticsDto>> Statistics(
        Guid seasonId,
        [FromQuery] Guid? competitionId,
        CancellationToken ct) =>
        Ok(await seasons.GetStatisticsAsync(UserId, seasonId, competitionId, ct));

    /// <summary>The manager's decisive moments this season.</summary>
    [HttpGet("{seasonId:guid}/moments")]
    public async Task<ActionResult<TactIQ.Application.Live.MomentRecordDto>> Moments(Guid seasonId, CancellationToken ct) =>
        Ok(await seasons.GetMomentRecordAsync(UserId, seasonId, ct));

    /// <summary>One played match: timeline, both sides' numbers, every player's line.</summary>
    [HttpGet("{seasonId:guid}/matches/{matchId:guid}")]
    public async Task<ActionResult<MatchDetailDto>> Match(Guid seasonId, Guid matchId, CancellationToken ct) =>
        Ok(await matchDetails.GetAsync(UserId, seasonId, matchId, ct));

    /// <summary>One club's matches this season in every competition, played and to come.</summary>
    [HttpGet("{seasonId:guid}/teams/{teamId:guid}/matches")]
    public async Task<ActionResult<IReadOnlyList<MatchDto>>> TeamMatches(Guid seasonId, Guid teamId, CancellationToken ct) =>
        Ok(await seasons.GetTeamMatchesAsync(UserId, seasonId, teamId, ct));

    /// <summary>One player's season: every match he played and the totals.</summary>
    [HttpGet("{seasonId:guid}/players/{playerId:guid}")]
    public async Task<ActionResult<PlayerSeasonDto>> Player(Guid seasonId, Guid playerId, CancellationToken ct) =>
        Ok(await playerSeasons.GetAsync(UserId, seasonId, playerId, ct));

    [HttpGet("{seasonId:guid}/head-to-head")]
    public async Task<ActionResult<HeadToHeadSummary>> HeadToHead(
        Guid seasonId,
        [FromQuery] Guid teamA,
        [FromQuery] Guid teamB,
        CancellationToken ct) =>
        Ok(await seasons.GetHeadToHeadAsync(UserId, seasonId, teamA, teamB, ct));

    /// <summary>
    /// Plays the next week of every league at once. Pass includeUserMatch=true
    /// to settle the manager's own match instead of leaving it to be played.
    /// </summary>
    [HttpPost("{seasonId:guid}/simulate-week")]
    public async Task<ActionResult<IReadOnlyList<SimulateWeekResult>>> SimulateWeek(
        Guid seasonId,
        [FromQuery] bool includeUserMatch,
        CancellationToken ct) =>
        Ok(await seasons.SimulateAllLeaguesAsync(UserId, seasonId, includeUserMatch, ct));

    /// <summary>The save's settings: whether decisive moments are played, and with sound.</summary>
    [HttpPatch("{seasonId:guid}/settings")]
    public async Task<ActionResult<SeasonSummaryDto>> Settings(Guid seasonId, SeasonSettingsRequest request, CancellationToken ct) =>
        Ok(await seasons.UpdateSettingsAsync(UserId, seasonId, request, ct));

    [HttpDelete("{seasonId:guid}")]
    public async Task<IActionResult> Delete(Guid seasonId, CancellationToken ct) =>
        await seasons.DeleteAsync(UserId, seasonId, ct) ? NoContent() : NotFound();
}

[ApiController]
[Authorize]
[Route("api/competitions")]
public class CompetitionsController(ISeasonService seasons) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    [HttpGet("{competitionId:guid}/standings")]
    public async Task<ActionResult<IReadOnlyList<StandingsRowDto>>> Standings(Guid competitionId, CancellationToken ct) =>
        Ok(await seasons.GetStandingsAsync(UserId, competitionId, ct));

    [HttpGet("{competitionId:guid}/fixtures")]
    public async Task<ActionResult<IReadOnlyList<MatchDto>>> Fixtures(
        Guid competitionId,
        [FromQuery] int? week,
        CancellationToken ct) =>
        Ok(await seasons.GetFixturesAsync(UserId, competitionId, week, ct));

    /// <summary>Plays one week of a single league.</summary>
    [HttpPost("{competitionId:guid}/simulate-week")]
    public async Task<ActionResult<SimulateWeekResult>> SimulateWeek(
        Guid competitionId,
        [FromQuery] bool includeUserMatch,
        CancellationToken ct) =>
        Ok(await seasons.SimulateWeekAsync(UserId, competitionId, includeUserMatch, ct));
}
