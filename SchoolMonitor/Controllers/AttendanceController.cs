using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using SchoolMonitor.Data.Entities;
using System.Security.Claims;

namespace SchoolMonitor.Controllers;

[Authorize(Roles = "Teacher,ClassTeacher,Admin")]
public class AttendanceController : Controller
{
    private readonly AppDbContext _db;

    public AttendanceController(AppDbContext db) => _db = db;

    // 1. СТРАНИЦА ОТМЕТКИ (Вывод всей таблицы)
    public async Task<IActionResult> Index(int? classId, int? subjectId)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        var subjectsQuery = _db.Subjects.AsQueryable();
        var classesQuery = _db.SchoolClasses.AsQueryable();

        // Ограничение прав для учителя
        if (teacher != null && !isAdmin)
        {
            var allowed = await _db.TeacherSubjectClasses
                .Where(t => t.TeacherId == teacher.Id)
                .Select(t => new { t.SubjectId, t.SchoolClassId })
                .ToListAsync();

            var allowedSubjects = allowed.Select(a => a.SubjectId).Distinct().ToList();
            var allowedClasses = allowed.Select(a => a.SchoolClassId).Distinct().ToList();

            subjectsQuery = subjectsQuery.Where(s => allowedSubjects.Contains(s.Id));
            classesQuery = classesQuery.Where(c => allowedClasses.Contains(c.Id));

            if (classId.HasValue && !allowedClasses.Contains(classId.Value)) classId = null;
            if (subjectId.HasValue && !allowedSubjects.Contains(subjectId.Value)) subjectId = null;
        }

        var model = new List<Student>();
        var attendances = new List<Attendance>();

        if (classId.HasValue && subjectId.HasValue)
        {
            // Берем всех учеников этого класса
            model = await _db.Students
                .Include(s => s.User)
                .Where(s => s.SchoolClassId == classId)
                .ToListAsync();

            // Берем ВСЮ посещаемость по этому предмету и классу (за все время)
            attendances = await _db.Attendances
                .Where(a => a.SubjectId == subjectId && a.Student.SchoolClassId == classId)
                .OrderBy(a => a.Date)
                .ToListAsync();
        }

        ViewBag.Classes = new SelectList(await classesQuery.ToListAsync(), "Id", "Name", classId);
        ViewBag.Subjects = new SelectList(await subjectsQuery.ToListAsync(), "Id", "Name", subjectId);
        ViewBag.SelectedClassId = classId;
        ViewBag.SelectedSubjectId = subjectId;

        ViewBag.Students = model;
        ViewBag.Attendances = attendances;

        // Получаем уникальные даты, по которым уже есть записи
        ViewBag.Dates = attendances.Select(a => a.Date.Date).Distinct().OrderBy(d => d).ToList();

        return View();
    }

    // 2. СОХРАНЕНИЕ (POST) — принимает статус для конкретного ученика на конкретную дату
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveStatus(int studentId, int subjectId, DateTime date, string status)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);

        if (teacher == null && !User.IsInRole("Admin")) return Forbid();

        // Ищем запись
        var existing = await _db.Attendances
            .FirstOrDefaultAsync(a => a.StudentId == studentId && a.SubjectId == subjectId && a.Date.Date == date.Date);

        if (existing != null)
        {
            existing.Status = status;
        }
        else
        {
            _db.Attendances.Add(new Attendance
            {
                StudentId = studentId,
                SubjectId = subjectId,
                TeacherId = teacher?.Id ?? 1,
                Date = date,
                Status = status
            });
        }

        await _db.SaveChangesAsync();
        return Json(new { success = true }); // Возвращаем ответ для AJAX
    }
}