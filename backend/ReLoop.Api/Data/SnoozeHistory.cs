namespace ReLoop.Api.Data;

public class SnoozeHistory
{
    public int Id { get; set; }
    public int ProblemId { get; set; }
    public DateOnly SnoozedAt { get; set; }
    public int PostponeDays { get; set; }
    public DateOnly NewNextReviewDate { get; set; }
    public DateTime CreatedAt { get; set; }

    public Problem? Problem { get; set; }
}
