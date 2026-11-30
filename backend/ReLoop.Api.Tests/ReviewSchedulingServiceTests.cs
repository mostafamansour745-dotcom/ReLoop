using Microsoft.EntityFrameworkCore;
using ReLoop.Api.Data;
using ReLoop.Api.Services;

namespace ReLoop.Api.Tests;

public class ReviewSchedulingServiceTests
{
    private static ReviewSchedulingService CreateService(ReLoopDbContext db) =>
        new(db, new OwnershipHelper(db));

    [Fact]
    public async Task CreateProblem_SetsInitialStateAndSevenDaySchedule()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var today = new DateOnly(2026, 12, 1);

        var result = await service.CreateProblemAsync("user-1", "Two Sum", "LeetCode", "https://leetcode.com/problems/two-sum", today);

        Assert.True(result.IsSuccess);
        Assert.Equal(ProblemStatus.NotReviewed, result.Value!.Status);
        Assert.Equal(0, result.Value.ReviewLevel);
        Assert.Equal(new DateOnly(2026, 12, 8), result.Value.NextReviewDate);
        Assert.False(result.Value.IsArchived);
        Assert.False(result.Value.CanUndo);
        Assert.Empty(db.ReviewHistories);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/p")]
    [InlineData("not-a-url")]
    public async Task CreateProblem_RejectsNonHttpSchemes(string invalidUrl)
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);

        var result = await service.CreateProblemAsync("user-1", "Two Sum", "LeetCode", invalidUrl, new DateOnly(2026, 12, 1));

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorType.ValidationError, result.Error!.Type);
    }

    [Fact]
    public async Task UpdateProblem_UpdatesMetadataOnlyWithoutAlteringScheduleOrHistory()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var created = (await service.CreateProblemAsync("user-1", "Two Sum", "LeetCode", null, new DateOnly(2026, 12, 1))).Value!;

        var updated = await service.UpdateProblemAsync("user-1", created.Id, "Two Sum II", "NeetCode", "https://neetcode.io/1");

        Assert.True(updated.IsSuccess);
        Assert.Equal("Two Sum II", updated.Value!.Name);
        Assert.Equal("NeetCode", updated.Value.Source);
        Assert.Equal("https://neetcode.io/1", updated.Value.Url);
        Assert.Equal(created.Status, updated.Value.Status);
        Assert.Equal(created.ReviewLevel, updated.Value.ReviewLevel);
        Assert.Equal(created.NextReviewDate, updated.Value.NextReviewDate);
        Assert.Empty(db.ReviewHistories);
    }

    [Fact]
    public async Task SubmitReview_SolvedIndependently_ProgressesAndCapsAt90Days()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, new DateOnly(2026, 1, 1))).Value!;

        var d1 = new DateOnly(2026, 1, 8);
        var r1 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, d1)).Value!;
        Assert.Equal(d1.AddDays(14), r1.NextReviewDate);
        Assert.Equal(1, r1.ReviewLevel);

        var d2 = d1.AddDays(14);
        var r2 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, d2)).Value!;
        Assert.Equal(d2.AddDays(30), r2.NextReviewDate);
        Assert.Equal(2, r2.ReviewLevel);

        var d3 = d2.AddDays(30);
        var r3 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, d3)).Value!;
        Assert.Equal(d3.AddDays(60), r3.NextReviewDate);
        Assert.Equal(3, r3.ReviewLevel);

        var d4 = d3.AddDays(60);
        var r4 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, d4)).Value!;
        Assert.Equal(d4.AddDays(90), r4.NextReviewDate);
        Assert.Equal(3, r4.ReviewLevel);

        var d5 = d4.AddDays(90);
        var r5 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, d5)).Value!;
        Assert.Equal(d5.AddDays(90), r5.NextReviewDate);
        Assert.Equal(3, r5.ReviewLevel);
    }

    [Fact]
    public async Task SubmitReview_SolvedWithHelpPreservesLevel_AndCouldntSolveResetsLevel()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, new DateOnly(2026, 1, 1))).Value!;

        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 8));
        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 22));

        var helpDate = new DateOnly(2026, 2, 21);
        var afterHelp = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedWithHelp, helpDate)).Value!;
        Assert.Equal(ProblemStatus.SolvedWithHelp, afterHelp.Status);
        Assert.Equal(helpDate.AddDays(14), afterHelp.NextReviewDate);
        Assert.Equal(2, afterHelp.ReviewLevel);

        var nextIndepDate = new DateOnly(2026, 3, 7);
        var afterIndep = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, nextIndepDate)).Value!;
        Assert.Equal(nextIndepDate.AddDays(60), afterIndep.NextReviewDate);
        Assert.Equal(3, afterIndep.ReviewLevel);

        var failDate = new DateOnly(2026, 5, 6);
        var afterFail = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.CouldntSolve, failDate)).Value!;
        Assert.Equal(ProblemStatus.CouldntSolve, afterFail.Status);
        Assert.Equal(failDate.AddDays(14), afterFail.NextReviewDate);
        Assert.Equal(0, afterFail.ReviewLevel);
    }

    [Fact]
    public async Task SubmitReview_EarlyAndSameDayMultipleAttempts_RecalculatesFromActualDate()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var createdDate = new DateOnly(2026, 1, 1);
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, createdDate)).Value!;

        var earlyDate = new DateOnly(2026, 1, 3);
        var first = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.CouldntSolve, earlyDate)).Value!;
        Assert.Equal(earlyDate.AddDays(14), first.NextReviewDate);

        var second = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, earlyDate)).Value!;
        Assert.Equal(ProblemStatus.SolvedIndependently, second.Status);
        Assert.Equal(earlyDate.AddDays(14), second.NextReviewDate);
        Assert.Equal(1, second.ReviewLevel);
        Assert.Equal(2, await db.ReviewHistories.CountAsync());
    }

    [Fact]
    public async Task Snooze_DueOnlyAndLocksUndo_PreservesStatusAndLevel()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, new DateOnly(2026, 1, 1))).Value!;

        // Not due yet (due 2026-01-08)
        var earlySnooze = await service.SnoozeProblemAsync("user-1", p.Id, 7, new DateOnly(2026, 1, 5));
        Assert.False(earlySnooze.IsSuccess);
        Assert.Equal(ServiceErrorType.Conflict, earlySnooze.Error!.Type);

        // Review on 2026-01-08 -> due 2026-01-22, level = 1
        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 8));

        // Snooze on due date 2026-01-22 for 30 days
        var snoozed = await service.SnoozeProblemAsync("user-1", p.Id, 30, new DateOnly(2026, 1, 22));
        Assert.True(snoozed.IsSuccess);
        Assert.Equal(new DateOnly(2026, 2, 21), snoozed.Value!.NextReviewDate);
        Assert.Equal(ProblemStatus.SolvedIndependently, snoozed.Value.Status);
        Assert.Equal(1, snoozed.Value.ReviewLevel);
        Assert.False(snoozed.Value.CanUndo);
        Assert.Equal(1, await db.SnoozeHistories.CountAsync());
        Assert.Equal(1, await db.ReviewHistories.CountAsync());

        // Subsequent Undo must be rejected
        var undoAfterSnooze = await service.UndoLastReviewAsync("user-1", p.Id);
        Assert.False(undoAfterSnooze.IsSuccess);
    }

    [Fact]
    public async Task Undo_RestoresSnapshotMarksIsUndone_AndBlocksChainedOrPostArchiveUndo()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, new DateOnly(2026, 1, 1))).Value!;

        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 8));
        var second = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.CouldntSolve, new DateOnly(2026, 1, 22))).Value!;
        Assert.True(second.CanUndo);
        Assert.Equal(0, second.ReviewLevel);

        var undone = await service.UndoLastReviewAsync("user-1", p.Id);
        Assert.True(undone.IsSuccess);
        Assert.Equal(ProblemStatus.SolvedIndependently, undone.Value!.Status);
        Assert.Equal(1, undone.Value.ReviewLevel);
        Assert.Equal(new DateOnly(2026, 1, 22), undone.Value.NextReviewDate);
        Assert.False(undone.Value.CanUndo);

        // History row retained, not deleted
        Assert.Equal(2, await db.ReviewHistories.CountAsync());
        var latestRow = await db.ReviewHistories.OrderByDescending(r => r.Id).FirstAsync();
        Assert.True(latestRow.IsUndone);

        // Chained undo rejected
        var chainedUndo = await service.UndoLastReviewAsync("user-1", p.Id);
        Assert.False(chainedUndo.IsSuccess);

        // Submit new review, then archive & restore -> UndoLocked remains permanent
        var third = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 22))).Value!;
        Assert.True(third.CanUndo);

        var archived = (await service.ArchiveProblemAsync("user-1", p.Id)).Value!;
        Assert.True(archived.IsArchived);
        Assert.False(archived.CanUndo);

        var undoWhileArchived = await service.UndoLastReviewAsync("user-1", p.Id);
        Assert.False(undoWhileArchived.IsSuccess);

        var restored = (await service.RestoreProblemAsync("user-1", p.Id)).Value!;
        Assert.False(restored.IsArchived);
        Assert.False(restored.CanUndo);
        Assert.Equal(third.NextReviewDate, restored.NextReviewDate);

        var undoAfterRestore = await service.UndoLastReviewAsync("user-1", p.Id);
        Assert.False(undoAfterRestore.IsSuccess);
    }

    [Fact]
    public async Task GetReviewQueue_FiltersActiveDueAndSortsByDateThenStatusPriority()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        await TestDbHelper.SeedUserAsync(db, "user-2", "u2@example.com");
        var service = CreateService(db);

        var today = new DateOnly(2026, 2, 10);

        // Older due date (2026-02-08)
        var older = (await service.CreateProblemAsync("user-1", "Older", "LC", null, new DateOnly(2026, 2, 1))).Value!;

        // Same due date (2026-02-10) across all 4 statuses
        var pIndep = (await service.CreateProblemAsync("user-1", "Indep", "LC", null, new DateOnly(2026, 1, 1))).Value!;
        await service.SubmitReviewAsync("user-1", pIndep.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 27)); // +14 = 2026-02-10

        var pHelp = (await service.CreateProblemAsync("user-1", "Help", "LC", null, new DateOnly(2026, 1, 1))).Value!;
        await service.SubmitReviewAsync("user-1", pHelp.Id, ReviewResult.SolvedWithHelp, new DateOnly(2026, 1, 27)); // +14 = 2026-02-10

        var pFail = (await service.CreateProblemAsync("user-1", "Fail", "LC", null, new DateOnly(2026, 1, 1))).Value!;
        await service.SubmitReviewAsync("user-1", pFail.Id, ReviewResult.CouldntSolve, new DateOnly(2026, 1, 27)); // +14 = 2026-02-10

        var pNotRev = (await service.CreateProblemAsync("user-1", "NotRev", "LC", null, new DateOnly(2026, 2, 3))).Value!; // +7 = 2026-02-10

        // Excluded: future due date
        await service.CreateProblemAsync("user-1", "Future", "LC", null, new DateOnly(2026, 2, 5)); // +7 = 2026-02-12

        // Excluded: archived due problem
        var pArch = (await service.CreateProblemAsync("user-1", "Archived", "LC", null, new DateOnly(2026, 2, 1))).Value!;
        await service.ArchiveProblemAsync("user-1", pArch.Id);

        // Excluded: another user's due problem
        await service.CreateProblemAsync("user-2", "OtherUser", "LC", null, new DateOnly(2026, 2, 1));

        var queue = await service.GetReviewQueueAsync("user-1", today);

        Assert.Equal(
            [older.Id, pNotRev.Id, pFail.Id, pHelp.Id, pIndep.Id],
            queue.Select(q => q.Id).ToArray());
    }
}
