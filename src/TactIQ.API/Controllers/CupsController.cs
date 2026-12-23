using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.DomesticCups;

namespace TactIQ.API.Controllers;

/// <summary>
/// Each country's cup in a season. The ties are played with the weeks, by the
/// season's own simulate call; this controller only reads them.
/// </summary>
[ApiController]
[Authorize]
[Route("api/seasons/{seasonId:guid}/cups")]
public class CupsController(IDomesticCupService cups) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DomesticCupDto>>> List(Guid seasonId, CancellationToken ct) =>
        Ok(await cups.GetCupsAsync(UserId, seasonId, ct));
}
