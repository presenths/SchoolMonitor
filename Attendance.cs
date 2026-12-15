namespace SchoolMonitor.Data.Entities;

public class Attendance
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;

    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;

    public DateTime Date { get; set; }

    public string Status { get; set; } = "Present"; // Present, AbsentRespectful, AbsentUnexcused, Late
}