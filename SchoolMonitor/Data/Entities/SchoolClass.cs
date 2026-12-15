using System.ComponentModel.DataAnnotations;

namespace SchoolMonitor.Data.Entities;

public class SchoolClass
{
    public int Id { get; set; }

    [Required, MaxLength(10)]
    public string Name { get; set; } = null!; // "7А", "11Б"

    public int GradeLevel { get; set; } // 7, 11

    public int? ClassTeacherId { get; set; }
    public Teacher? ClassTeacher { get; set; }

    public ICollection<Student> Students { get; set; } = new List<Student>();
}