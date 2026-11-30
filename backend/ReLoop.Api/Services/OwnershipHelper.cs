using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ReLoop.Api.Data;

namespace ReLoop.Api.Services;

/// <summary>
/// Centralized ownership helper enforcing per-user data isolation on Problems and related records.
/// </summary>
public sealed class OwnershipHelper
{
    private readonly ReLoopDbContext _db;

    public OwnershipHelper(ReLoopDbContext db)
    {
        _db = db;
    }

    public Task<Problem?> GetOwnedProblemAsync(
        int problemId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        return _db.Problems
            .FirstOrDefaultAsync(p => p.Id == problemId && p.UserId == userId, cancellationToken);
    }

    public static string? GetUserId(ClaimsPrincipal principal)
    {
        return principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");
    }
}
