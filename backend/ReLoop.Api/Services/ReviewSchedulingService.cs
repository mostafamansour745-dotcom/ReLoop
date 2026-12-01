using Microsoft.EntityFrameworkCore;
using ReLoop.Api.Data;

namespace ReLoop.Api.Services;

/// <summary>
/// Centralized state authority for all Problem, Review, Snooze, Undo, Archive, and Restore transitions.
/// </summary>
public sealed class ReviewSchedulingService
{
    private readonly ReLoopDbContext _db;
    private readonly OwnershipHelper _ownership;

    public ReviewSchedulingService(ReLoopDbContext db, OwnershipHelper ownership)
    {
        _db = db;
        _ownership = ownership;
    }

    public async Task<ServiceResult<ProblemSummaryDto>> CreateProblemAsync(
        string userId,
        string name,
        string source,
        string? url,
        DateOnly localDate,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateProblemFields(name, source, url);
        if (validation.Error is not null)
        {
            return ServiceResult<ProblemSummaryDto>.Validation(validation.Error);
        }

        var problem = new Problem
        {
            UserId = userId,
            Name = validation.Name,
            Source = validation.Source,
            Url = validation.Url,
            Status = ProblemStatus.NotReviewed,
            ReviewLevel = 0,
            NextReviewDate = localDate.AddDays(DomainConstants.InitialReviewOffsetDays),
            IsArchived = false,
            CreatedAt = DateTime.UtcNow
        };

        _db.Problems.Add(problem);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProblemSummaryDto>.Success(ToDto(problem, canUndo: false));
    }

    public async Task<ServiceResult<ProblemSummaryDto>> UpdateProblemAsync(
        string userId,
        int problemId,
        string name,
        string source,
        string? url,
        CancellationToken cancellationToken = default)
    {
        var problem = await _ownership.GetOwnedProblemAsync(problemId, userId, cancellationToken);
        if (problem is null)
        {
            return ServiceResult<ProblemSummaryDto>.NotFound();
        }

        if (problem.IsArchived)
        {
            return ServiceResult<ProblemSummaryDto>.Conflict("Archived problems must be restored before editing.");
        }

        var validation = ValidateProblemFields(name, source, url);
        if (validation.Error is not null)
        {
            return ServiceResult<ProblemSummaryDto>.Validation(validation.Error);
        }

        problem.Name = validation.Name;
        problem.Source = validation.Source;
        problem.Url = validation.Url;

        await _db.SaveChangesAsync(cancellationToken);

        var canUndo = await ComputeCanUndoAsync(problem, cancellationToken);
        return ServiceResult<ProblemSummaryDto>.Success(ToDto(problem, canUndo));
    }

    public async Task<ServiceResult<ProblemSummaryDto>> GetProblemByIdAsync(
        string userId,
        int problemId,
        CancellationToken cancellationToken = default)
    {
        var problem = await _ownership.GetOwnedProblemAsync(problemId, userId, cancellationToken);
        if (problem is null)
        {
            return ServiceResult<ProblemSummaryDto>.NotFound();
        }

        var canUndo = await ComputeCanUndoAsync(problem, cancellationToken);
        return ServiceResult<ProblemSummaryDto>.Success(ToDto(problem, canUndo));
    }

    public async Task<IReadOnlyList<ProblemSummaryDto>> GetActiveProblemsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Problems
            .AsNoTracking()
            .Where(p => p.UserId == userId && !p.IsArchived)
            .OrderBy(p => p.NextReviewDate)
            .ThenByDescending(p => p.CreatedAt)
            .Select(p => new ProblemSummaryDto(
                p.Id,
                p.Name,
                p.Source,
                p.Url,
                p.Status,
                p.NextReviewDate,
                p.ReviewLevel,
                p.IsArchived,
                p.CreatedAt,
                p.ReviewHistories
                    .OrderByDescending(r => r.Id)
                    .Select(r => !r.IsUndone && !r.UndoLocked)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProblemSummaryDto>> GetArchivedProblemsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Problems
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.IsArchived)
            .OrderBy(p => p.NextReviewDate)
            .ThenByDescending(p => p.CreatedAt)
            .Select(p => new ProblemSummaryDto(
                p.Id,
                p.Name,
                p.Source,
                p.Url,
                p.Status,
                p.NextReviewDate,
                p.ReviewLevel,
                p.IsArchived,
                p.CreatedAt,
                false))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProblemSummaryDto>> GetReviewQueueAsync(
        string userId,
        DateOnly localDate,
        CancellationToken cancellationToken = default)
    {
        // Order: oldest due date first, then status priority:
        // NotReviewed (0) -> CouldntSolve (1) -> SolvedWithHelp (2) -> SolvedIndependently (3)
        // Enum numeric values in ProblemStatus match this exact priority order.
        return await _db.Problems
            .AsNoTracking()
            .Where(p => p.UserId == userId && !p.IsArchived && p.NextReviewDate <= localDate)
            .OrderBy(p => p.NextReviewDate)
            .ThenBy(p => (int)p.Status)
            .ThenBy(p => p.Id)
            .Select(p => new ProblemSummaryDto(
                p.Id,
                p.Name,
                p.Source,
                p.Url,
                p.Status,
                p.NextReviewDate,
                p.ReviewLevel,
                p.IsArchived,
                p.CreatedAt,
                p.ReviewHistories
                    .OrderByDescending(r => r.Id)
                    .Select(r => !r.IsUndone && !r.UndoLocked)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<ProblemSummaryDto>> SubmitReviewAsync(
        string userId,
        int problemId,
        ReviewResult result,
        DateOnly localDate,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(result))
        {
            return ServiceResult<ProblemSummaryDto>.Validation("Invalid review result.");
        }

        var problem = await _ownership.GetOwnedProblemAsync(problemId, userId, cancellationToken);
        if (problem is null)
        {
            return ServiceResult<ProblemSummaryDto>.NotFound();
        }

        if (problem.IsArchived)
        {
            return ServiceResult<ProblemSummaryDto>.Conflict("Archived problems cannot be reviewed until restored.");
        }

        var historyEntry = new ReviewHistory
        {
            ProblemId = problem.Id,
            Result = result,
            ReviewedAt = localDate,
            IsUndone = false,
            UndoLocked = false,
            PreviousStatus = problem.Status,
            PreviousReviewLevel = problem.ReviewLevel,
            PreviousNextReviewDate = problem.NextReviewDate,
            CreatedAt = DateTime.UtcNow
        };

        ApplyReviewOutcome(problem, result, localDate);

        _db.ReviewHistories.Add(historyEntry);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProblemSummaryDto>.Success(ToDto(problem, canUndo: true));
    }

    public async Task<ServiceResult<ProblemSummaryDto>> SnoozeProblemAsync(
        string userId,
        int problemId,
        int postponeDays,
        DateOnly localDate,
        CancellationToken cancellationToken = default)
    {
        if (!DomainConstants.SnoozeOptionDays.Contains(postponeDays))
        {
            return ServiceResult<ProblemSummaryDto>.Validation("Snooze period must be 7, 14, or 30 days.");
        }

        var problem = await _ownership.GetOwnedProblemAsync(problemId, userId, cancellationToken);
        if (problem is null)
        {
            return ServiceResult<ProblemSummaryDto>.NotFound();
        }

        if (problem.IsArchived)
        {
            return ServiceResult<ProblemSummaryDto>.Conflict("Archived problems cannot be snoozed until restored.");
        }

        if (problem.NextReviewDate > localDate)
        {
            return ServiceResult<ProblemSummaryDto>.Conflict("Snooze is available only for due problems.");
        }

        var newNextReviewDate = localDate.AddDays(postponeDays);
        problem.NextReviewDate = newNextReviewDate;

        await LockLatestUndoableReviewAsync(problem.Id, cancellationToken);

        _db.SnoozeHistories.Add(new SnoozeHistory
        {
            ProblemId = problem.Id,
            SnoozedAt = localDate,
            PostponeDays = postponeDays,
            NewNextReviewDate = newNextReviewDate,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProblemSummaryDto>.Success(ToDto(problem, canUndo: false));
    }

    public async Task<ServiceResult<ProblemSummaryDto>> UndoLastReviewAsync(
        string userId,
        int problemId,
        CancellationToken cancellationToken = default)
    {
        var problem = await _ownership.GetOwnedProblemAsync(problemId, userId, cancellationToken);
        if (problem is null)
        {
            return ServiceResult<ProblemSummaryDto>.NotFound();
        }

        if (problem.IsArchived)
        {
            return ServiceResult<ProblemSummaryDto>.Conflict("Archived problems cannot have reviews undone until restored.");
        }

        var latestReview = await GetLatestReviewAsync(problem.Id, cancellationToken);
        if (latestReview is null || latestReview.IsUndone || latestReview.UndoLocked)
        {
            return ServiceResult<ProblemSummaryDto>.Conflict("The latest review is not eligible to be undone.");
        }

        problem.Status = latestReview.PreviousStatus;
        problem.ReviewLevel = latestReview.PreviousReviewLevel;
        problem.NextReviewDate = latestReview.PreviousNextReviewDate;
        latestReview.IsUndone = true;

        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProblemSummaryDto>.Success(ToDto(problem, canUndo: false));
    }

    public async Task<ServiceResult<ProblemSummaryDto>> ArchiveProblemAsync(
        string userId,
        int problemId,
        CancellationToken cancellationToken = default)
    {
        var problem = await _ownership.GetOwnedProblemAsync(problemId, userId, cancellationToken);
        if (problem is null)
        {
            return ServiceResult<ProblemSummaryDto>.NotFound();
        }

        if (problem.IsArchived)
        {
            return ServiceResult<ProblemSummaryDto>.Conflict("Problem is already archived.");
        }

        problem.IsArchived = true;
        await LockLatestUndoableReviewAsync(problem.Id, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProblemSummaryDto>.Success(ToDto(problem, canUndo: false));
    }

    public async Task<ServiceResult<ProblemSummaryDto>> RestoreProblemAsync(
        string userId,
        int problemId,
        CancellationToken cancellationToken = default)
    {
        var problem = await _ownership.GetOwnedProblemAsync(problemId, userId, cancellationToken);
        if (problem is null)
        {
            return ServiceResult<ProblemSummaryDto>.NotFound();
        }

        if (!problem.IsArchived)
        {
            return ServiceResult<ProblemSummaryDto>.Conflict("Problem is not archived.");
        }

        problem.IsArchived = false;
        await _db.SaveChangesAsync(cancellationToken);

        var canUndo = await ComputeCanUndoAsync(problem, cancellationToken);
        return ServiceResult<ProblemSummaryDto>.Success(ToDto(problem, canUndo));
    }

    private static void ApplyReviewOutcome(Problem problem, ReviewResult result, DateOnly localDate)
    {
        switch (result)
        {
            case ReviewResult.SolvedIndependently:
                var maxIntervalIndex = DomainConstants.ProgressionIntervalDays.Length - 1;
                var levelIndex = Math.Clamp(problem.ReviewLevel, 0, maxIntervalIndex);
                var days = DomainConstants.ProgressionIntervalDays[levelIndex];
                problem.NextReviewDate = localDate.AddDays(days);
                problem.ReviewLevel = Math.Min(problem.ReviewLevel + 1, DomainConstants.ProgressionIntervalDays.Length);
                problem.Status = ProblemStatus.SolvedIndependently;
                break;

            case ReviewResult.SolvedWithHelp:
                var currentIntervalDays = problem.ReviewLevel > 0
                    ? DomainConstants.ProgressionIntervalDays[Math.Clamp(problem.ReviewLevel - 1, 0, DomainConstants.ProgressionIntervalDays.Length - 1)]
                    : DomainConstants.InitialReviewOffsetDays;
                var helpDays = Math.Max(currentIntervalDays / 2, DomainConstants.MinHelpIntervalDays);
                problem.NextReviewDate = localDate.AddDays(helpDays);
                problem.Status = ProblemStatus.SolvedWithHelp;
                break;

            case ReviewResult.CouldntSolve:
                var failureDays = problem.Status == ProblemStatus.CouldntSolve
                    ? DomainConstants.RepeatedFailureIntervalDays
                    : DomainConstants.FirstFailureIntervalDays;
                problem.NextReviewDate = localDate.AddDays(failureDays);
                problem.ReviewLevel = 0;
                problem.Status = ProblemStatus.CouldntSolve;
                break;
        }
    }

    private Task<ReviewHistory?> GetLatestReviewAsync(int problemId, CancellationToken cancellationToken)
    {
        return _db.ReviewHistories
            .Where(r => r.ProblemId == problemId)
            .OrderByDescending(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task LockLatestUndoableReviewAsync(int problemId, CancellationToken cancellationToken)
    {
        var latestReview = await GetLatestReviewAsync(problemId, cancellationToken);
        if (latestReview is not null && !latestReview.IsUndone && !latestReview.UndoLocked)
        {
            latestReview.UndoLocked = true;
        }
    }

    private async Task<bool> ComputeCanUndoAsync(Problem problem, CancellationToken cancellationToken)
    {
        if (problem.IsArchived)
        {
            return false;
        }

        var latestReview = await _db.ReviewHistories
            .AsNoTracking()
            .Where(r => r.ProblemId == problem.Id)
            .OrderByDescending(r => r.Id)
            .Select(r => new { r.IsUndone, r.UndoLocked })
            .FirstOrDefaultAsync(cancellationToken);

        return latestReview is not null && !latestReview.IsUndone && !latestReview.UndoLocked;
    }

    private static (string Name, string Source, string? Url, string? Error) ValidateProblemFields(
        string name,
        string source,
        string? url)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length == 0)
        {
            return (string.Empty, string.Empty, null, "Problem name is required.");
        }

        if (trimmedName.Length > DomainConstants.NameMaxLength)
        {
            return (string.Empty, string.Empty, null, $"Problem name must not exceed {DomainConstants.NameMaxLength} characters.");
        }

        var trimmedSource = source?.Trim() ?? string.Empty;
        if (trimmedSource.Length == 0)
        {
            return (string.Empty, string.Empty, null, "Problem source is required.");
        }

        if (trimmedSource.Length > DomainConstants.SourceMaxLength)
        {
            return (string.Empty, string.Empty, null, $"Problem source must not exceed {DomainConstants.SourceMaxLength} characters.");
        }

        string? normalizedUrl = null;
        if (!string.IsNullOrWhiteSpace(url))
        {
            var trimmedUrl = url.Trim();
            if (trimmedUrl.Length > DomainConstants.UrlMaxLength)
            {
                return (string.Empty, string.Empty, null, $"Problem URL must not exceed {DomainConstants.UrlMaxLength} characters.");
            }

            if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var parsed)
                || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
            {
                return (string.Empty, string.Empty, null, "Problem URL must use http or https scheme.");
            }

            normalizedUrl = trimmedUrl;
        }

        return (trimmedName, trimmedSource, normalizedUrl, null);
    }

    private static ProblemSummaryDto ToDto(Problem problem, bool canUndo) =>
        new(
            problem.Id,
            problem.Name,
            problem.Source,
            problem.Url,
            problem.Status,
            problem.NextReviewDate,
            problem.ReviewLevel,
            problem.IsArchived,
            problem.CreatedAt,
            canUndo);
}
