using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReLoop.Api.Services;

namespace ReLoop.Api.Controllers;

[ApiController]
[Route("api/review")]
[Authorize]
public class ReviewController : ControllerBase
{
    private readonly ReviewSchedulingService _schedulingService;

    public ReviewController(ReviewSchedulingService schedulingService)
    {
        _schedulingService = schedulingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProblemSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetReviewQueue([FromQuery] DateOnly? date, CancellationToken cancellationToken)
    {
        if (date is null)
        {
            return BadRequest(new { message = "Query parameter 'date' (YYYY-MM-DD) is required." });
        }

        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var queue = await _schedulingService.GetReviewQueueAsync(userId, date.Value, cancellationToken);
        return Ok(queue);
    }

    [HttpPost("{id:int}/result")]
    [ProducesResponseType(typeof(ProblemSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitReview(int id, [FromBody] SubmitReviewRequest request, CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var result = await _schedulingService.SubmitReviewAsync(
            userId,
            id,
            request.Result!.Value,
            request.LocalDate!.Value,
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpPost("{id:int}/snooze")]
    [ProducesResponseType(typeof(ProblemSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SnoozeProblem(int id, [FromBody] SnoozeProblemRequest request, CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var result = await _schedulingService.SnoozeProblemAsync(
            userId,
            id,
            request.PostponeDays!.Value,
            request.LocalDate!.Value,
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpPost("{id:int}/undo")]
    [ProducesResponseType(typeof(ProblemSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UndoLastReview(int id, CancellationToken cancellationToken)
    {
        var userId = OwnershipHelper.GetUserId(User);
        if (userId is null) return Unauthorized();

        var result = await _schedulingService.UndoLastReviewAsync(userId, id, cancellationToken);
        return this.ToActionResult(result);
    }
}
