using ReLoop.Api.Data;

namespace ReLoop.Api.Services;

public sealed record ProblemSummaryDto(
    int Id,
    string Name,
    string Source,
    string? Url,
    ProblemStatus Status,
    DateOnly NextReviewDate,
    int ReviewLevel,
    bool IsArchived,
    DateTime CreatedAt,
    bool CanUndo);
