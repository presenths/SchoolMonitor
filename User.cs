using System.ComponentModel.DataAnnotations;

namespace SchoolMonitor.Data.Entities;

public class User
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string FullName { get; set; } = null!;

    [Required, MaxLength(100)]
    public string Login { get; set; } = null!;

    [Required]
    public string PasswordHash { get; set; } = null!;

    [Required, MaxLength(30)]
    public string Role { get; set; } = null!; // Admin, Teacher, ClassTeacher, Student, Parent

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Навигация
    public Student? StudentProfile { get; set; }
    public Teacher? TeacherProfile { get; set; }
    public Parent? ParentProfile { get; set; }
}