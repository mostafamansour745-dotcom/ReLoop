using System.ComponentModel.DataAnnotations;
using ReLoop.Api.Data;

namespace ReLoop.Api.Controllers;

public sealed record CreateProblemRequest(
    [Required] string Name,
    [Required] string Source,
    string? Url,
    [Required] DateOnly? LocalDate);

public sealed record UpdateProblemRequest(
    [Required] string Name,
    [Required] string Source,
    string? Url);

public sealed record SubmitReviewRequest(
    [Required] ReviewResult? Result,
    [Required] DateOnly? LocalDate);

public sealed record SnoozeProblemRequest(
    [Required] int? PostponeDays,
    [Required] DateOnly? LocalDate);
