using System.ComponentModel.DataAnnotations;

namespace SchoolMonitor.Data.Entities;

public class Student
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int SchoolClassId { get; set; }
    public SchoolClass SchoolClass { get; set; } = null!;

    [MaxLength(50)]
    public string? CardNumber { get; set; }

    public ICollection<Mark> Marks { get; set; } = new List<Mark>();
    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    public ICollection<HomeworkSubmission> HomeworkSubmissions { get; set; } = new List<HomeworkSubmission>();
}