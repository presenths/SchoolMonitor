using System.ComponentModel.DataAnnotations;

namespace SchoolMonitor.Data.Entities;

public class Subject
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = null!;

    public ICollection<TeacherSubjectClass> TeacherSubjectClasses { get; set; } = new List<TeacherSubjectClass>();
}