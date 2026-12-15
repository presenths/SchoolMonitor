using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using System.Security.Claims;

namespace SchoolMonitor.Controllers;

[Authorize(Roles = "Student,Parent")]
public class StudentController : Controller
{
    private readonly AppDbContext _db;

    public StudentController(AppDbContext db) => _db = db;

    public async Task<IActionResult> MyGrades()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var student = await _db.Students
            .Include(s => s.SchoolClass)
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId);

        // Если это родитель, ищем ученика, привязанного к нему
        if (student == null)
        {
            var parent = await _db.Parents.FirstOrDefaultAsync(p => p.UserId == userId);
            if (parent != null)
            {
                var parentStudent = await _db.ParentStudents
                    .Include(ps => ps.Student).ThenInclude(s => s.SchoolClass)
                    .Include(ps => ps.Student).ThenInclude(s => s.User)
                    .FirstOrDefaultAsync(ps => ps.ParentId == parent.Id);

                if (parentStudent != null)
                {
                    student = parentStudent.Student;
                }
            }
        }

        if (student == null)
        {
            ViewBag.Error = "Ваш профиль ученика не найден в системе.";
            return View(new List<SchoolMonitor.Data.Entities.Mark>());
        }

        // Получаем оценки
        var marks = await _db.Marks
            .Include(m => m.Subject)
            .Include(m => m.Period)
            .Where(m => m.StudentId == student.Id)
            .OrderByDescending(m => m.Date)
            .ToListAsync();

        ViewBag.StudentName = student.User.FullName;
        ViewBag.ClassName = student.SchoolClass.Name;

        // ДАННЫЕ ДЛЯ ГРАФИКА: Считаем средний балл по каждому предмету
        var chartData = await _db.Marks
            .Where(m => m.StudentId == student.Id)
            .GroupBy(m => m.Subject.Name)
            .Select(g => new
            {
                Subject = g.Key,
                Average = Math.Round(g.Average(m => m.Value), 1)
            })
            .ToListAsync();

        // Передаем данные в View через JSON
        ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(chartData.Select(c => c.Subject));
        ViewBag.ChartValues = System.Text.Json.JsonSerializer.Serialize(chartData.Select(c => c.Average));

        // Домашние задания
        ViewBag.Homeworks = await _db.Homeworks
            .Include(h => h.Subject)
            .Where(h => h.SchoolClassId == student.SchoolClassId)
            .OrderByDescending(h => h.DueDate)
            .ToListAsync();

        ViewBag.Submissions = await _db.HomeworkSubmissions
            .Where(s => s.StudentId == student.Id)
            .ToListAsync();

        // Данные о посещаемости ученика
        ViewBag.Attendances = await _db.Attendances
            .Include(a => a.Subject)
            .Where(a => a.StudentId == student.Id)
            .OrderByDescending(a => a.Date)
            .ToListAsync();

        return View(marks);
    }
}