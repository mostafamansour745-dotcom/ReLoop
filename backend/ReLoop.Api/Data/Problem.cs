using Microsoft.AspNetCore.Identity;

namespace ReLoop.Api.Data;

public class Problem
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string? Url { get; set; }
    public ProblemStatus Status { get; set; }
    public DateOnly NextReviewDate { get; set; }
    public int ReviewLevel { get; set; }
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; }

    public IdentityUser? User { get; set; }
    public ICollection<ReviewHistory> ReviewHistories { get; set; } = [];
    public ICollection<SnoozeHistory> SnoozeHistories { get; set; } = [];
}
