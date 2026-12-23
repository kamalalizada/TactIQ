using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.Scouting;

namespace TactIQ.API.Controllers;

/// <summary>Scouts sent to watch players the manager does not know.</summary>
[ApiController]
[Authorize]
[Route("api/seasons/{seasonId:guid}/scouting")]
public class ScoutingController(IScoutingService scouting) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    [HttpGet]
    public async Task<ActionResult<ScoutingDto>> Get(Guid seasonId, CancellationToken ct) =>
        Ok(await scouting.GetAsync(UserId, seasonId, ct));

    [HttpPost]
    public async Task<ActionResult<ScoutReportDto>> Send(Guid seasonId, ScoutRequest request, CancellationToken ct) =>
        Ok(await scouting.SendAsync(UserId, seasonId, request.PlayerId, ct));
}
