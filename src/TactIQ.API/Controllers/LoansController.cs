using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.Transfers;

namespace TactIQ.API.Controllers;

/// <summary>Season-long loans, in and out of the manager's club.</summary>
[ApiController]
[Authorize]
[Route("api/seasons/{seasonId:guid}/loans")]
public class LoansController(ILoanService loans) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    [HttpGet]
    public async Task<ActionResult<LoansDto>> Get(Guid seasonId, CancellationToken ct) =>
        Ok(await loans.GetAsync(UserId, seasonId, ct));

    [HttpPost("borrow")]
    public async Task<ActionResult<LoanResultDto>> Borrow(Guid seasonId, LoanRequest request, CancellationToken ct) =>
        Ok(await loans.BorrowAsync(UserId, seasonId, request.PlayerId, ct));

    [HttpPost("lend")]
    public async Task<ActionResult<LoanResultDto>> Lend(Guid seasonId, LoanRequest request, CancellationToken ct) =>
        Ok(await loans.LendAsync(UserId, seasonId, request.PlayerId, ct));
}
