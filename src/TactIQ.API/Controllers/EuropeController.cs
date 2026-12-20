using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.Europe;
using TactIQ.Application.Seasons;

namespace TactIQ.API.Controllers;

/// <summary>
/// The European competitions of a season. They are played with the weeks, by
/// the season's own simulate call; this controller only reads them.
/// </summary>
[ApiController]
[Authorize]
[Route("api/seasons/{seasonId:guid}/europe")]
public class EuropeController(IEuropeService europe) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EuropeOverviewDto>>> Overview(Guid seasonId, CancellationToken ct) =>
        Ok(await europe.GetOverviewAsync(UserId, seasonId, ct));

    /// <summary>The manager's matches in the coming week, in the order they are played.</summary>
    [HttpGet("my-week")]
    public async Task<ActionResult<IReadOnlyList<MatchDto>>> MyWeek(Guid seasonId, CancellationToken ct) =>
        Ok(await europe.GetUserWeekAsync(UserId, seasonId, ct));
}
