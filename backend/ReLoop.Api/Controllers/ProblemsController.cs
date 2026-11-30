using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReLoop.Api.Services;

namespace ReLoop.Api.Controllers;

[ApiController]
[Route("api/problems")]
[Authorize]
public class ProblemsController : ControllerBase
{
    private readonly ReviewSchedulingService _schedulingService;

    public ProblemsController(ReviewSchedulingService schedulingService)
    {
        _schedulingService = schedulingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProblemSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveProblems(CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var problems = await _schedulingService.GetActiveProblemsAsync(userId, cancellationToken);
        return Ok(problems);
    }

    [HttpGet("archived")]
    [ProducesResponseType(typeof(IReadOnlyList<ProblemSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetArchivedProblems(CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var problems = await _schedulingService.GetArchivedProblemsAsync(userId, cancellationToken);
        return Ok(problems);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProblemSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProblemById(int id, CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var result = await _schedulingService.GetProblemByIdAsync(userId, id, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProblemSummaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateProblem([FromBody] CreateProblemRequest request, CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var result = await _schedulingService.CreateProblemAsync(
            userId,
            request.Name,
            request.Source,
            request.Url,
            request.LocalDate!.Value,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetProblemById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProblemSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateProblem(int id, [FromBody] UpdateProblemRequest request, CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var result = await _schedulingService.UpdateProblemAsync(
            userId,
            id,
            request.Name,
            request.Source,
            request.Url,
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpPost("{id:int}/archive")]
    [ProducesResponseType(typeof(ProblemSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ArchiveProblem(int id, CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var result = await _schedulingService.ArchiveProblemAsync(userId, id, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("{id:int}/restore")]
    [ProducesResponseType(typeof(ProblemSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RestoreProblem(int id, CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var result = await _schedulingService.RestoreProblemAsync(userId, id, cancellationToken);
        return this.ToActionResult(result);
    }
}
