namespace ReLoop.Api.Data;

public class ReviewHistory
{
    public int Id { get; set; }
    public int ProblemId { get; set; }
    public ReviewResult Result { get; set; }
    public DateOnly ReviewedAt { get; set; }
    public bool IsUndone { get; set; }
    public bool UndoLocked { get; set; }
    public ProblemStatus PreviousStatus { get; set; }
    public int PreviousReviewLevel { get; set; }
    public DateOnly PreviousNextReviewDate { get; set; }
    public DateTime CreatedAt { get; set; }

    public Problem? Problem { get; set; }
}
