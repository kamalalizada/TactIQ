using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.Opponents;

namespace TactIQ.API.Controllers;

/// <summary>The report on the managed club's next opponent.</summary>
[ApiController]
[Authorize]
[Route("api/seasons/{seasonId:guid}/opponent")]
public class OpponentController(IOpponentReportService reports) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    /// <summary>The next opponent's expected plan; 204 when the club has no match to come.</summary>
    [HttpGet]
    public async Task<ActionResult<OpponentReportDto>> Get(Guid seasonId, CancellationToken ct) =>
        await reports.GetAsync(UserId, seasonId, ct) is { } report ? Ok(report) : NoContent();

    /// <summary>The scout's suggestions for the next match; 204 when the club has no match to come.</summary>
    [HttpGet("advice")]
    public async Task<ActionResult<ScoutAdviceReportDto>> Advice(Guid seasonId, CancellationToken ct) =>
        await reports.AdviseAsync(UserId, seasonId, ct) is { } advice ? Ok(advice) : NoContent();
}
