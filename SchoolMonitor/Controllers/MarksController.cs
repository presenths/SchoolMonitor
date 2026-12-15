using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using SchoolMonitor.Data.Entities;
using SchoolMonitor.Models;
using System.Security.Claims;

namespace SchoolMonitor.Controllers;

[Authorize(Roles = "Teacher,ClassTeacher,Admin")]
public class MarksController : Controller
{
    private readonly AppDbContext _db;

    public MarksController(AppDbContext db) => _db = db;

    // =====================================================================
    // 1. ОТОБРАЖЕНИЕ ЖУРНАЛА
    // =====================================================================
    public async Task<IActionResult> Index(int? subjectId, int? classId, int? periodId)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        var query = _db.Marks
            .Include(m => m.Student).ThenInclude(s => s.User)
            .Include(m => m.Subject)
            .Include(m => m.Period)
            .AsQueryable();

        // Ограничение прав для учителя (видит только свои оценки)
        if (teacher != null && !isAdmin)
        {
            var allowed = _db.TeacherSubjectClasses
                .Where(t => t.TeacherId == teacher.Id)
                .Select(t => new { t.SubjectId, t.SchoolClassId });

            query = query.Where(m => allowed.Any(a => a.SubjectId == m.SubjectId
                                                   && a.SchoolClassId == m.Student.SchoolClassId));
        }

        // Фильтры
        if (subjectId.HasValue) query = query.Where(m => m.SubjectId == subjectId);
        if (classId.HasValue) query = query.Where(m => m.Student.SchoolClassId == classId);
        if (periodId.HasValue) query = query.Where(m => m.PeriodId == periodId);

        // ФОРМИРОВАНИЕ СПИСКОВ ДЛЯ ВЫПАДАЮЩИХ МЕНЮ (только если это не Админ)
        if (!isAdmin)
        {
            var studentsQuery = _db.Students.Include(s => s.User).Include(s => s.SchoolClass).AsQueryable();
            var subjectsQuery = _db.Subjects.AsQueryable();

            if (teacher != null)
            {
                var allowed = await _db.TeacherSubjectClasses
                    .Where(t => t.TeacherId == teacher.Id)
                    .Select(t => new { t.SubjectId, t.SchoolClassId })
                    .ToListAsync();

                var allowedSubjectIds = allowed.Select(a => a.SubjectId).Distinct().ToList();
                var allowedClassIds = allowed.Select(a => a.SchoolClassId).Distinct().ToList();

                studentsQuery = studentsQuery.Where(s => allowedClassIds.Contains(s.SchoolClassId));
                subjectsQuery = subjectsQuery.Where(s => allowedSubjectIds.Contains(s.Id));
            }

            var studentsList = await studentsQuery
                .Select(s => new { Id = s.Id, Name = s.User.FullName + " (" + s.SchoolClass.Name + ")" })
                .ToListAsync();

            ViewBag.Students = new SelectList(studentsList, "Id", "Name");
            ViewBag.SubjectsForForm = new SelectList(await subjectsQuery.ToListAsync(), "Id", "Name");
            ViewBag.PeriodsForForm = new SelectList(await _db.Periods.Where(p => !p.IsClosed).ToListAsync(), "Id", "Name");
        }

        // Списки для фильтров (видны всем)
        ViewBag.SubjectsFilter = new SelectList(await _db.Subjects.ToListAsync(), "Id", "Name", subjectId);
        ViewBag.ClassesFilter = new SelectList(await _db.SchoolClasses.ToListAsync(), "Id", "Name", classId);
        ViewBag.PeriodsFilter = new SelectList(await _db.Periods.ToListAsync(), "Id", "Name", periodId);

        var model = new MarksFilterViewModel
        {
            Marks = await query.OrderByDescending(m => m.Date).ToListAsync(),
            SelectedSubjectId = subjectId,
            SelectedClassId = classId,
            SelectedPeriodId = periodId
        };

        return View(model);
    }

    // =====================================================================
    // 2. СОХРАНЕНИЕ НОВОЙ ОЦЕНКИ (только для учителей)
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Teacher,ClassTeacher")]
    public async Task<IActionResult> Create(Mark mark)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);

        if (teacher == null) return Forbid();

        var period = await _db.Periods.FindAsync(mark.PeriodId);
        if (period == null || period.IsClosed)
        {
            TempData["Error"] = "Период закрыт, выставление отметок невозможно";
            return RedirectToAction(nameof(Index));
        }

        var student = await _db.Students.FindAsync(mark.StudentId);
        var allowed = await _db.TeacherSubjectClasses.AnyAsync(t =>
            t.TeacherId == teacher.Id &&
            t.SubjectId == mark.SubjectId &&
            t.SchoolClassId == student!.SchoolClassId);

        if (!allowed)
        {
            TempData["Error"] = "У вас нет прав выставлять оценки по этому предмету в данном классе!";
            return RedirectToAction(nameof(Index));
        }

        mark.TeacherId = teacher.Id;
        mark.Date = DateTime.UtcNow;
        _db.Marks.Add(mark);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Оценка успешно выставлена!";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // 3. РЕДАКТИРОВАНИЕ ОЦЕНКИ (GET)
    // =====================================================================
    public async Task<IActionResult> Edit(int id)
    {
        var mark = await _db.Marks
            .Include(m => m.Student).ThenInclude(s => s.User)
            .Include(m => m.Subject)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (mark == null) return NotFound();

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        // Учитель может редактировать только свои оценки
        if (teacher != null && !isAdmin && mark.TeacherId != teacher.Id)
        {
            TempData["Error"] = "Вы можете редактировать только свои оценки!";
            return RedirectToAction(nameof(Index));
        }

        return View(mark);
    }

    // =====================================================================
    // 4. РЕДАКТИРОВАНИЕ ОЦЕНКИ (POST)
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, int value, string markType, string? comment)
    {
        var mark = await _db.Marks.FindAsync(id);
        if (mark == null) return NotFound();

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        var period = await _db.Periods.FindAsync(mark.PeriodId);
        if (period == null || period.IsClosed)
        {
            TempData["Error"] = "Период закрыт, редактирование невозможно";
            return RedirectToAction(nameof(Index));
        }

        if (teacher != null && !isAdmin && mark.TeacherId != teacher.Id)
        {
            TempData["Error"] = "У вас нет прав на редактирование этой оценки!";
            return RedirectToAction(nameof(Index));
        }

        mark.Value = value;
        mark.MarkType = markType;
        mark.Comment = comment;
        mark.Date = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Оценка успешно изменена!";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // 5. УДАЛЕНИЕ ОЦЕНКИ (POST)
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var mark = await _db.Marks.FindAsync(id);
        if (mark == null) return NotFound();

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        if (teacher != null && !isAdmin && mark.TeacherId != teacher.Id)
        {
            TempData["Error"] = "У вас нет прав на удаление этой оценки!";
            return RedirectToAction(nameof(Index));
        }

        _db.Marks.Remove(mark);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Оценка удалена.";
        return RedirectToAction(nameof(Index));
    }
}