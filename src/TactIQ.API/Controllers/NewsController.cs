using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.News;

namespace TactIQ.API.Controllers;

/// <summary>The manager's news feed.</summary>
[ApiController]
[Authorize]
[Route("api/seasons/{seasonId:guid}/news")]
public class NewsController(INewsService news) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    [HttpGet]
    public async Task<ActionResult<NewsFeedDto>> Get(Guid seasonId, [FromQuery] int take = 50, CancellationToken ct = default) =>
        Ok(await news.GetAsync(UserId, seasonId, take, ct));

    [HttpPost("read")]
    public async Task<IActionResult> MarkRead(Guid seasonId, CancellationToken ct)
    {
        await news.MarkReadAsync(UserId, seasonId, ct);
        return NoContent();
    }
}
