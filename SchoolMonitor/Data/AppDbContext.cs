using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data.Entities;

namespace SchoolMonitor.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<SchoolClass> SchoolClasses => Set<SchoolClass>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<TeacherSubjectClass> TeacherSubjectClasses => Set<TeacherSubjectClass>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Parent> Parents => Set<Parent>();
    public DbSet<ParentStudent> ParentStudents => Set<ParentStudent>();
    public DbSet<Period> Periods => Set<Period>();
    public DbSet<Mark> Marks => Set<Mark>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Homework> Homeworks => Set<Homework>();
    public DbSet<HomeworkSubmission> HomeworkSubmissions => Set<HomeworkSubmission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().HasIndex(u => u.Login).IsUnique();

        modelBuilder.Entity<TeacherSubjectClass>()
            .HasOne(t => t.Teacher).WithMany(t => t.TeacherSubjectClasses)
            .HasForeignKey(t => t.TeacherId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TeacherSubjectClass>()
            .HasOne(t => t.Subject).WithMany(s => s.TeacherSubjectClasses)
            .HasForeignKey(t => t.SubjectId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TeacherSubjectClass>()
            .HasOne(t => t.SchoolClass).WithMany()
            .HasForeignKey(t => t.SchoolClassId).OnDelete(DeleteBehavior.Restrict);

        // Запрет удаления ученика/учителя при наличии отметок — на уровне логики (архивирование),
        // на уровне БД — ограничиваем каскадное удаление:
        modelBuilder.Entity<Mark>()
            .HasOne(m => m.Student).WithMany(s => s.Marks)
            .HasForeignKey(m => m.StudentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Mark>()
            .HasOne(m => m.Teacher).WithMany()
            .HasForeignKey(m => m.TeacherId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Attendance>()
            .HasOne(a => a.Student).WithMany(s => s.Attendances)
            .HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HomeworkSubmission>()
            .HasOne(h => h.Student).WithMany(s => s.HomeworkSubmissions)
            .HasForeignKey(h => h.StudentId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HomeworkSubmission>()
            .HasIndex(h => new { h.HomeworkId, h.StudentId }).IsUnique();

        modelBuilder.Entity<ParentStudent>()
            .HasOne(ps => ps.Parent)
            .WithMany(p => p.Children)
            .HasForeignKey(ps => ps.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ParentStudent>()
            .HasOne(ps => ps.Student)
            .WithMany()
            .HasForeignKey(ps => ps.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}