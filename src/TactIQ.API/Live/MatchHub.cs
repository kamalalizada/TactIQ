using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TactIQ.Application.Abstractions;

namespace TactIQ.API.Live;

[Authorize]
public class MatchHub(IAppDbContext db) : Hub
{
    public static string GroupFor(Guid matchId) => $"match:{matchId}";

    /// <summary>Follows a match's ticks. Only the manager whose save the match
    /// is in may join, before kick-off or during it.</summary>
    public async Task JoinMatch(Guid matchId)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        var owns = userId is not null && await db.Matches.AnyAsync(m => m.Id == matchId
            && db.Seasons.Any(s => s.Id == m.Competition.SeasonId && s.UserId == userId));
        if (!owns)
            throw new HubException("Matç tapılmadı.");

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupFor(matchId));
    }

    public Task LeaveMatch(Guid matchId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupFor(matchId));
}
