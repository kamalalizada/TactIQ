using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TactIQ.Application.Careers;
using TactIQ.Application.Seasons;

namespace TactIQ.API.Controllers;

/// <summary>The manager's office: the club's books, the board and the contracts.</summary>
[ApiController]
[Authorize]
[Route("api/seasons/{seasonId:guid}/club")]
public class ClubController(IClubOfficeService office) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? throw new InvalidOperationException("Authenticated user has no id claim.");

    [HttpGet]
    public async Task<ActionResult<ClubOfficeDto>> Get(Guid seasonId, CancellationToken ct) =>
        Ok(await office.GetAsync(UserId, seasonId, ct));

    [HttpPost("contracts/{playerId:guid}/renew")]
    public async Task<ActionResult<ContractDto>> Renew(
        Guid seasonId, Guid playerId, RenewContractRequest request, CancellationToken ct) =>
        Ok(await office.RenewAsync(UserId, seasonId, playerId, request.Years, ct));

    /// <summary>Starts a new stand, paid from the budget now; it opens after some weeks.</summary>
    [HttpPost("stadium")]
    public async Task<ActionResult<ClubOfficeDto>> BuildStand(Guid seasonId, CancellationToken ct) =>
        Ok(await office.BuildStandAsync(UserId, seasonId, ct));

    /// <summary>Sets one backroom post: fitness coach, physio or youth coach.</summary>
    [HttpPost("staff")]
    public async Task<ActionResult<ClubOfficeDto>> SetStaff(Guid seasonId, SetStaffRequest request, CancellationToken ct) =>
        Ok(await office.SetStaffAsync(UserId, seasonId, request.Role, request.Level, ct));

    /// <summary>Signs a boy from the academy to the squad.</summary>
    [HttpPost("academy/{prospectId:guid}/sign")]
    public async Task<ActionResult<ClubOfficeDto>> SignProspect(Guid seasonId, Guid prospectId, CancellationToken ct) =>
        Ok(await office.DecideProspectAsync(UserId, seasonId, prospectId, sign: true, ct));

    /// <summary>Lets a boy from the academy go.</summary>
    [HttpPost("academy/{prospectId:guid}/release")]
    public async Task<ActionResult<ClubOfficeDto>> ReleaseProspect(Guid seasonId, Guid prospectId, CancellationToken ct) =>
        Ok(await office.DecideProspectAsync(UserId, seasonId, prospectId, sign: false, ct));

    /// <summary>Signs one of this season's sponsor offers.</summary>
    [HttpPost("sponsor")]
    public async Task<ActionResult<ClubOfficeDto>> SignSponsor(Guid seasonId, SignSponsorRequest request, CancellationToken ct) =>
        Ok(await office.SignSponsorAsync(UserId, seasonId, request.Deal, ct));

    /// <summary>The club's records in this save: wins, defeats, scorers and fees.</summary>
    [HttpGet("records")]
    public async Task<ActionResult<ClubRecordsDto>> Records(Guid seasonId, CancellationToken ct) =>
        Ok(await office.RecordsAsync(UserId, seasonId, ct));

    /// <summary>Asks the board for transfer money; once in each half of the season.</summary>
    [HttpPost("budget-request")]
    public async Task<ActionResult<BudgetAnswerDto>> AskForBudget(Guid seasonId, CancellationToken ct) =>
        Ok(await office.AskForBudgetAsync(UserId, seasonId, ct));

    /// <summary>Tells one of the manager's players he will play in the next match.</summary>
    [HttpPost("players/{playerId:guid}/promise")]
    public async Task<ActionResult<PlayerDto>> Promise(Guid seasonId, Guid playerId, CancellationToken ct) =>
        Ok(await office.PromiseAsync(UserId, seasonId, playerId, ct));

    /// <summary>The press conference after the manager's latest match, or why there is none.</summary>
    [HttpGet("press")]
    public async Task<ActionResult<PressConferenceDto>> Press(Guid seasonId, CancellationToken ct) =>
        Ok(await office.PressAsync(UserId, seasonId, ct));

    /// <summary>Answers the press about the latest match; once for each match.</summary>
    [HttpPost("press")]
    public async Task<ActionResult<PressResultDto>> AnswerPress(
        Guid seasonId, PressAnswerRequest request, CancellationToken ct) =>
        Ok(await office.AnswerPressAsync(UserId, seasonId, request.Answer, ct));
}
