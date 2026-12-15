using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using SchoolMonitor.Data.Entities;
using System.Security.Claims;

namespace SchoolMonitor.Controllers;

[Authorize]
public class HomeworksController : Controller
{
    private readonly AppDbContext _db;

    public HomeworksController(AppDbContext db) => _db = db;

    // =====================================================================
    // 1. СПИСОК ДОМАШНИХ ЗАДАНИЙ (С фильтрацией по ролям и загрузкой сдач)
    // =====================================================================
    public async Task<IActionResult> Index()
    {
        var query = _db.Homeworks
            .Include(h => h.Subject)
            .Include(h => h.SchoolClass)
            .Include(h => h.Submissions).ThenInclude(s => s.Student).ThenInclude(s => s.User)
            .AsQueryable();

        // ФИЛЬТРАЦИЯ И ЗАГРУЗКА ДЛЯ УЧЕНИКА
        if (User.IsInRole("Student"))
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var student = await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);

            if (student != null)
            {
                // Оставляем только ДЗ его класса
                query = query.Where(h => h.SchoolClassId == student.SchoolClassId);

                // Передаем сдачи этого ученика, чтобы в View отрисовать его ответы
                ViewBag.MySubmissions = await _db.HomeworkSubmissions
                    .Where(s => s.StudentId == student.Id)
                    .ToListAsync();
            }
        }
        // ФИЛЬТРАЦИЯ ДЛЯ РОДИТЕЛЯ
        else if (User.IsInRole("Parent"))
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            // ВАЖНО: Добавлено .ThenInclude(s => s.User), чтобы подтянуть имя ученика
            var parent = await _db.Parents
                .Include(p => p.Children)
                    .ThenInclude(c => c.Student)
                        .ThenInclude(s => s.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            var student = parent?.Children.FirstOrDefault()?.Student;
            if (student != null)
            {
                query = query.Where(h => h.SchoolClassId == student.SchoolClassId);

                // Передаем сдачи ребенка
                ViewBag.MySubmissions = await _db.HomeworkSubmissions
                    .Where(s => s.StudentId == student.Id)
                    .ToListAsync();

                // Теперь student.User не будет null
                ViewBag.ChildName = student.User?.FullName ?? "Ученик";
            }
        }
        // ФИЛЬТРАЦИЯ ДЛЯ УЧИТЕЛЯ
        else if (User.IsInRole("Teacher") || User.IsInRole("ClassTeacher"))
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);

            if (teacher != null)
            {
                var allowed = _db.TeacherSubjectClasses
                    .Where(t => t.TeacherId == teacher.Id)
                    .Select(t => new { t.SubjectId, t.SchoolClassId });

                query = query.Where(h => allowed.Any(a => a.SubjectId == h.SubjectId
                                                       && a.SchoolClassId == h.SchoolClassId));
            }
        }

        var homeworks = await query.OrderByDescending(h => h.DueDate).ToListAsync();
        return View(homeworks);
    }

    // =====================================================================
    // 2. ФОРМА СОЗДАНИЯ ДЗ (GET) - только свои предметы и классы
    // =====================================================================
    [Authorize(Roles = "Teacher,ClassTeacher")]
    public async Task<IActionResult> Create()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        var subjectsQuery = _db.Subjects.AsQueryable();
        var classesQuery = _db.SchoolClasses.AsQueryable();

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
        }

        ViewBag.Subjects = new SelectList(await subjectsQuery.ToListAsync(), "Id", "Name");
        ViewBag.Classes = new SelectList(await classesQuery.ToListAsync(), "Id", "Name");

        return View();
    }

    // =====================================================================
    // 3. СОХРАНЕНИЕ НОВОГО ДЗ (POST) - с проверкой безопасности
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Teacher,ClassTeacher,Admin")]
    public async Task<IActionResult> Create(Homework homework)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        if (teacher == null && !isAdmin) return Forbid();

        // ПРОВЕРКА БЕЗОПАСНОСТИ: имеет ли учитель право создавать ДЗ для этого предмета и класса?
        if (teacher != null && !isAdmin)
        {
            var allowed = await _db.TeacherSubjectClasses.AnyAsync(t =>
                t.TeacherId == teacher.Id &&
                t.SubjectId == homework.SubjectId &&
                t.SchoolClassId == homework.SchoolClassId);

            if (!allowed)
            {
                TempData["Error"] = "У вас нет прав создавать задания по этому предмету в данном классе!";
                return RedirectToAction(nameof(Index));
            }
            homework.TeacherId = teacher.Id;
        }
        else
        {
            var firstTeacher = await _db.Teachers.FirstOrDefaultAsync();
            homework.TeacherId = firstTeacher?.Id ?? 1;
        }

        homework.IssuedAt = DateTime.UtcNow;

        // Убираем из валидации навигационные свойства, чтобы EF Core не ругался
        ModelState.Remove("Teacher");
        ModelState.Remove("Subject");
        ModelState.Remove("SchoolClass");

        if (ModelState.IsValid)
        {
            _db.Homeworks.Add(homework);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Домашнее задание успешно создано!";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Subjects = new SelectList(await _db.Subjects.ToListAsync(), "Id", "Name");
        ViewBag.Classes = new SelectList(await _db.SchoolClasses.ToListAsync(), "Id", "Name");
        return View(homework);
    }

    // =====================================================================
    // 4. СДАЧА ДЗ УЧЕНИКОМ (POST)
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Submit(int homeworkId, string textAnswer)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var student = await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);

        if (student == null) return Forbid();

        var existing = await _db.HomeworkSubmissions
            .FirstOrDefaultAsync(s => s.HomeworkId == homeworkId && s.StudentId == student.Id);

        if (existing != null)
        {
            // Если уже сдавал, обновляем ответ и ставим статус "Сдано" (на проверку)
            existing.TextAnswer = textAnswer;
            existing.SubmittedAt = DateTime.UtcNow;
            existing.Status = "Submitted";
        }
        else
        {
            // Если сдает впервые
            var submission = new HomeworkSubmission
            {
                HomeworkId = homeworkId,
                StudentId = student.Id,
                SubmittedAt = DateTime.UtcNow,
                TextAnswer = textAnswer,
                Status = "Submitted"
            };
            _db.HomeworkSubmissions.Add(submission);
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Задание успешно сдано!";

        // Возвращаем ученика в раздел ДЗ
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // 5. ПРОВЕРКА ДЗ УЧИТЕЛЕМ (POST)
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Teacher,ClassTeacher,Admin")]
    public async Task<IActionResult> Review(int submissionId, string status, string comment)
    {
        var submission = await _db.HomeworkSubmissions.FindAsync(submissionId);
        if (submission != null)
        {
            submission.Status = status;
            submission.ReviewComment = comment;
            submission.ReviewedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Оценка за ДЗ сохранена!";
        }
        return RedirectToAction(nameof(Index));
    }
}