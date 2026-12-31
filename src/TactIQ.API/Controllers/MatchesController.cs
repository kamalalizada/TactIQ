using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.Live;
using TactIQ.Application.Matches;

namespace TactIQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api/matches")]
public class MatchesController(ILiveMatchService live, IMatchDetailService details) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    /// <summary>Who plays, in which save, and whether it is over: what the live page needs before kick-off.</summary>
    [HttpGet("{matchId:guid}")]
    public async Task<ActionResult<MatchHeaderDto>> Header(Guid matchId, CancellationToken ct) =>
        Ok(await details.GetHeaderAsync(UserId, matchId, ct));

    /// <summary>Kicks off the manager's own match as a live, ticking session.</summary>
    [HttpPost("{matchId:guid}/start-live")]
    public async Task<ActionResult<LiveStateDto>> StartLive(Guid matchId, StartLiveRequest request, CancellationToken ct) =>
        Ok(await live.StartAsync(UserId, matchId, request, ct));

    [HttpGet("{matchId:guid}/live")]
    public ActionResult<LiveStateDto> GetLive(Guid matchId)
    {
        var state = live.GetState(UserId, matchId);
        return state is null ? NotFound() : Ok(state);
    }

    [HttpPatch("{matchId:guid}/tactics")]
    public async Task<ActionResult<LiveStateDto>> UpdateTactics(Guid matchId, TacticsUpdateRequest request, CancellationToken ct) =>
        Ok(await live.UpdateTacticsAsync(UserId, matchId, request, ct));

    [HttpPost("{matchId:guid}/speed")]
    public ActionResult<LiveStateDto> SetSpeed(Guid matchId, SetSpeedRequest request) =>
        Ok(live.SetSpeed(UserId, matchId, request.SpeedMultiplier));

    [HttpPost("{matchId:guid}/pause")]
    public ActionResult<LiveStateDto> Pause(Guid matchId) => Ok(live.SetPaused(UserId, matchId, true));

    [HttpPost("{matchId:guid}/resume")]
    public ActionResult<LiveStateDto> Resume(Guid matchId) => Ok(live.SetPaused(UserId, matchId, false));

    /// <summary>The manager's half-time team talk; only while the match stands at half-time.</summary>
    [HttpPost("{matchId:guid}/talk")]
    public ActionResult<LiveStateDto> Talk(Guid matchId, HalfTimeTalkRequest request) =>
        Ok(live.TalkAtHalfTime(UserId, matchId, request.Tone));

    /// <summary>The manager's strike or dive at a decisive moment; only while the match stands at one.</summary>
    [HttpPost("{matchId:guid}/moment")]
    public async Task<ActionResult<LiveStateDto>> Moment(Guid matchId, MomentAnswerRequest request) =>
        Ok(await live.AnswerMomentAsync(UserId, matchId, request));

    /// <summary>The manager's order of penalty takers, while the match stands before its shoot-out.</summary>
    [HttpPost("{matchId:guid}/shootout-order")]
    public ActionResult<LiveStateDto> ShootoutOrder(Guid matchId, ShootoutOrderRequest request) =>
        Ok(live.SetShootoutOrder(UserId, matchId, request));

    /// <summary>Skips the remaining minutes and settles the match immediately.</summary>
    [HttpPost("{matchId:guid}/finish")]
    public async Task<ActionResult<LiveStateDto>> Finish(Guid matchId, CancellationToken ct) =>
        Ok(await live.FinishNowAsync(UserId, matchId, ct));
}
