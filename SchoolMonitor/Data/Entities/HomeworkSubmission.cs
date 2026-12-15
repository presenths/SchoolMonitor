namespace SchoolMonitor.Data.Entities;

public class HomeworkSubmission
{
    public int Id { get; set; }

    public int HomeworkId { get; set; }
    public Homework Homework { get; set; } = null!;

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public bool IsLate { get; set; }

    public string? TextAnswer { get; set; }
    public string? FilePath { get; set; }

    public string Status { get; set; } = "Submitted"; // Submitted, Accepted, Rework, NotDone

    public string? ReviewComment { get; set; }
    public DateTime? ReviewedAt { get; set; }
}