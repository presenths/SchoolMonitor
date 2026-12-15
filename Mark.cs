namespace SchoolMonitor.Data.Entities;

public class Mark
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;

    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;

    public int PeriodId { get; set; }
    public Period Period { get; set; } = null!;

    public int Value { get; set; } // 2..5

    public string MarkType { get; set; } = "Current"; // Current, Test, Final

    public DateTime Date { get; set; } = DateTime.UtcNow;

    public string? Comment { get; set; }
}