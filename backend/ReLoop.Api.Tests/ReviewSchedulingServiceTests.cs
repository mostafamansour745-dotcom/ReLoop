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
        Assert.Equal(4, r4.ReviewLevel);

        var d5 = d4.AddDays(90);
        var r5 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, d5)).Value!;
        Assert.Equal(d5.AddDays(90), r5.NextReviewDate);
        Assert.Equal(4, r5.ReviewLevel);
    }

    [Fact]
    public async Task SubmitReview_SolvedWithHelp_HalvesCurrentIntervalWithSevenDayFloor_AndPreservesLevel()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);

        // Level 0 (initial 7d) -> Help => min 7 days, level remains 0
        var p0 = (await service.CreateProblemAsync("user-1", "P0", "LC", null, new DateOnly(2026, 1, 1))).Value!;
        var help0 = (await service.SubmitReviewAsync("user-1", p0.Id, ReviewResult.SolvedWithHelp, new DateOnly(2026, 1, 8))).Value!;
        Assert.Equal(new DateOnly(2026, 1, 15), help0.NextReviewDate);
        Assert.Equal(0, help0.ReviewLevel);

        // Progression: 14 -> 30 -> Help (15) -> Independent (60) -> Help (30) -> Independent (90) -> Help (45)
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, new DateOnly(2026, 1, 1))).Value!;

        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 8)); // -> level 1 (14d)
        var helpAt1 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedWithHelp, new DateOnly(2026, 1, 22))).Value!;
        Assert.Equal(new DateOnly(2026, 1, 29), helpAt1.NextReviewDate); // 14 / 2 = 7
        Assert.Equal(1, helpAt1.ReviewLevel);

        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 29)); // -> level 2 (30d)
        var helpAt2 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedWithHelp, new DateOnly(2026, 2, 28))).Value!;
        Assert.Equal(ProblemStatus.SolvedWithHelp, helpAt2.Status);
        Assert.Equal(new DateOnly(2026, 3, 15), helpAt2.NextReviewDate); // 30 / 2 = 15
        Assert.Equal(2, helpAt2.ReviewLevel);

        var indepAfterHelp = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 3, 15))).Value!;
        Assert.Equal(new DateOnly(2026, 5, 14), indepAfterHelp.NextReviewDate); // 60d
        Assert.Equal(3, indepAfterHelp.ReviewLevel);

        var helpAt3 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedWithHelp, new DateOnly(2026, 5, 14))).Value!;
        Assert.Equal(new DateOnly(2026, 6, 13), helpAt3.NextReviewDate); // 60 / 2 = 30
        Assert.Equal(3, helpAt3.ReviewLevel);

        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 6, 13)); // -> level 4 (90d)
        var helpAt4 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedWithHelp, new DateOnly(2026, 9, 11))).Value!;
        Assert.Equal(new DateOnly(2026, 10, 26), helpAt4.NextReviewDate); // 90 / 2 = 45
        Assert.Equal(4, helpAt4.ReviewLevel);
    }

    [Fact]
    public async Task SubmitReview_CouldntSolve_Schedules3DaysFirstThen7DaysOnRepeat_AndResetsLevel()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, new DateOnly(2026, 1, 1))).Value!;

        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 8));
        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 22));

        // First failure -> 3 days, level reset to 0
        var fail1Date = new DateOnly(2026, 2, 21);
        var fail1 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.CouldntSolve, fail1Date)).Value!;
        Assert.Equal(ProblemStatus.CouldntSolve, fail1.Status);
        Assert.Equal(fail1Date.AddDays(3), fail1.NextReviewDate);
        Assert.Equal(0, fail1.ReviewLevel);

        // Repeated failure -> 7 days, level remains 0
        var fail2Date = fail1Date.AddDays(3);
        var fail2 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.CouldntSolve, fail2Date)).Value!;
        Assert.Equal(ProblemStatus.CouldntSolve, fail2.Status);
        Assert.Equal(fail2Date.AddDays(7), fail2.NextReviewDate);
        Assert.Equal(0, fail2.ReviewLevel);

        // Independent success restarts from 14 days
        var indepDate = fail2Date.AddDays(7);
        var indep = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, indepDate)).Value!;
        Assert.Equal(indepDate.AddDays(14), indep.NextReviewDate);
        Assert.Equal(1, indep.ReviewLevel);
    }

    [Fact]
    public async Task SubmitReview_ConsecutiveSolvedWithHelp_KeepsSameHalvedIntervalWithoutCumulativeHalving()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, new DateOnly(2026, 1, 1))).Value!;

        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 8));
        await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedIndependently, new DateOnly(2026, 1, 22)); // -> level 2 (30d)

        var help1Date = new DateOnly(2026, 2, 21);
        var help1 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedWithHelp, help1Date)).Value!;
        Assert.Equal(help1Date.AddDays(15), help1.NextReviewDate);
        Assert.Equal(2, help1.ReviewLevel);

        var help2Date = help1Date.AddDays(15);
        var help2 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedWithHelp, help2Date)).Value!;
        Assert.Equal(help2Date.AddDays(15), help2.NextReviewDate);
        Assert.Equal(2, help2.ReviewLevel);
    }

    [Fact]
    public async Task SubmitReview_CouldntSolveThenHelpThenCouldntSolve_ResetsFailureStreak()
    {
        var (db, conn) = TestDbHelper.CreateSqliteDb();
        await using var _ = conn;
        await using var __ = db;
        await TestDbHelper.SeedUserAsync(db, "user-1", "u1@example.com");
        var service = CreateService(db);
        var p = (await service.CreateProblemAsync("user-1", "P1", "LC", null, new DateOnly(2026, 1, 1))).Value!;

        var fail1 = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.CouldntSolve, new DateOnly(2026, 1, 8))).Value!;
        Assert.Equal(new DateOnly(2026, 1, 11), fail1.NextReviewDate); // +3 days

        var help = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.SolvedWithHelp, new DateOnly(2026, 1, 11))).Value!;
        Assert.Equal(ProblemStatus.SolvedWithHelp, help.Status);
        Assert.Equal(new DateOnly(2026, 1, 18), help.NextReviewDate); // +7 days

        var failAfterHelp = (await service.SubmitReviewAsync("user-1", p.Id, ReviewResult.CouldntSolve, new DateOnly(2026, 1, 18))).Value!;
        Assert.Equal(ProblemStatus.CouldntSolve, failAfterHelp.Status);
        Assert.Equal(new DateOnly(2026, 1, 21), failAfterHelp.NextReviewDate); // +3 days (first failure again)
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
        Assert.Equal(earlyDate.AddDays(3), first.NextReviewDate);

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
        await service.SubmitReviewAsync("user-1", pHelp.Id, ReviewResult.SolvedWithHelp, new DateOnly(2026, 2, 3)); // +7 = 2026-02-10

        var pFail = (await service.CreateProblemAsync("user-1", "Fail", "LC", null, new DateOnly(2026, 1, 1))).Value!;
        await service.SubmitReviewAsync("user-1", pFail.Id, ReviewResult.CouldntSolve, new DateOnly(2026, 2, 7)); // +3 = 2026-02-10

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
