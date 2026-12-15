using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using SchoolMonitor.Data.Entities;

namespace SchoolMonitor.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;

    public AdminController(AppDbContext db) => _db = db;

    // ================== ПОЛЬЗОВАТЕЛИ ==================
    public async Task<IActionResult> Users()
    {
        var users = await _db.Users.ToListAsync();
        return View(users);
    }

    public IActionResult CreateUser()
    {
        var roles = new List<string> { "Admin", "Teacher", "ClassTeacher", "Student", "Parent" };
        ViewBag.Roles = new SelectList(roles);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(string fullName, string login, string password, string role)
    {
        if (await _db.Users.AnyAsync(u => u.Login == login))
        {
            ModelState.AddModelError("login", "Пользователь с таким логином уже существует");
            ViewBag.Roles = new SelectList(new List<string> { "Admin", "Teacher", "ClassTeacher", "Student", "Parent" }, role);
            return View();
        }

        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(password);
        var hash = System.Convert.ToBase64String(sha256.ComputeHash(bytes));

        var user = new User { FullName = fullName, Login = login, PasswordHash = hash, Role = role, IsActive = true, CreatedAt = DateTime.UtcNow };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Пользователь {fullName} успешно создан!";
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> EditUser(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();
        var roles = new List<string> { "Admin", "Teacher", "ClassTeacher", "Student", "Parent" };
        ViewBag.Roles = new SelectList(roles, user.Role);
        return View(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(int id, string fullName, string login, string role, string? newPassword)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        if (await _db.Users.AnyAsync(u => u.Login == login && u.Id != id))
        {
            ModelState.AddModelError("login", "Этот логин уже занят");
            ViewBag.Roles = new SelectList(new List<string> { "Admin", "Teacher", "ClassTeacher", "Student", "Parent" }, role);
            return View(user);
        }

        user.FullName = fullName; user.Login = login; user.Role = role;

        if (!string.IsNullOrEmpty(newPassword))
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(newPassword);
            user.PasswordHash = System.Convert.ToBase64String(sha256.ComputeHash(bytes));
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Данные обновлены!";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user != null && user.Role != "Admin")
        {
            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Users));
    }

    // ================== УПРАВЛЕНИЕ ПРЕДМЕТАМИ ==================
    public async Task<IActionResult> Subjects()
    {
        var subjects = await _db.Subjects.ToListAsync();
        return View(subjects);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSubject(string subjectName)
    {
        if (!string.IsNullOrWhiteSpace(subjectName))
        {
            _db.Subjects.Add(new Subject { Name = subjectName });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Предмет добавлен!";
        }
        return RedirectToAction(nameof(Subjects));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        var subject = await _db.Subjects.FindAsync(id);
        if (subject != null)
        {
            // Проверка: если по предмету уже есть оценки, удалять нельзя
            if (await _db.Marks.AnyAsync(m => m.SubjectId == id))
            {
                TempData["Error"] = "Нельзя удалить предмет, по которому уже выставлены оценки!";
            }
            else
            {
                _db.Subjects.Remove(subject);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Предмет удален.";
            }
        }
        return RedirectToAction(nameof(Subjects));
    }

    // ================== УПРАВЛЕНИЕ КЛАССАМИ ==================
    public async Task<IActionResult> Classes()
    {
        var classes = await _db.SchoolClasses.ToListAsync();
        return View(classes);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddClass(string className, int gradeLevel)
    {
        if (!string.IsNullOrWhiteSpace(className))
        {
            _db.SchoolClasses.Add(new SchoolClass { Name = className, GradeLevel = gradeLevel });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Класс добавлен!";
        }
        return RedirectToAction(nameof(Classes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteClass(int id)
    {
        var cls = await _db.SchoolClasses.FindAsync(id);
        if (cls != null)
        {
            if (await _db.Students.AnyAsync(s => s.SchoolClassId == id))
            {
                TempData["Error"] = "Нельзя удалить класс, в котором есть ученики!";
            }
            else
            {
                _db.SchoolClasses.Remove(cls);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Класс удален.";
            }
        }
        return RedirectToAction(nameof(Classes));
    }

    // ================== НАЗНАЧЕНИЕ ПРЕПОДАВАТЕЛЯ ==================
    public async Task<IActionResult> AssignTeacher()
    {
        // Списки для выпадающих меню
        var teachers = await _db.Teachers.Include(t => t.User).ToListAsync();
        ViewBag.Teachers = new SelectList(teachers.Select(t => new { Id = t.Id, Name = t.User.FullName }), "Id", "Name");
        ViewBag.Subjects = new SelectList(await _db.Subjects.ToListAsync(), "Id", "Name");
        ViewBag.Classes = new SelectList(await _db.SchoolClasses.ToListAsync(), "Id", "Name");

        // Показываем текущие назначения
        var assignments = await _db.TeacherSubjectClasses
            .Include(t => t.Teacher).ThenInclude(t => t.User)
            .Include(t => t.Subject)
            .Include(t => t.SchoolClass)
            .ToListAsync();

        return View(assignments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTeacher(int teacherId, int subjectId, int classId)
    {
        // Проверяем, нет ли уже такой связки
        bool exists = await _db.TeacherSubjectClasses.AnyAsync(t =>
            t.TeacherId == teacherId && t.SubjectId == subjectId && t.SchoolClassId == classId);

        if (!exists)
        {
            _db.TeacherSubjectClasses.Add(new TeacherSubjectClass
            {
                TeacherId = teacherId,
                SubjectId = subjectId,
                SchoolClassId = classId
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Учитель успешно назначен!";
        }
        else
        {
            TempData["Error"] = "Этот учитель уже ведет данный предмет в этом классе.";
        }

        return RedirectToAction(nameof(AssignTeacher));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAssignment(int id)
    {
        var assignment = await _db.TeacherSubjectClasses.FindAsync(id);
        if (assignment != null)
        {
            _db.TeacherSubjectClasses.Remove(assignment);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Назначение отменено.";
        }
        return RedirectToAction(nameof(AssignTeacher));
    }
    // ================== НАЗНАЧЕНИЕ УЧЕНИКОВ В КЛАССЫ ==================
    public async Task<IActionResult> Students()
    {
        // Подгружаем учеников вместе с их текущими классами и пользователями
        var students = await _db.Students
            .Include(s => s.User)
            .Include(s => s.SchoolClass)
            .OrderBy(s => s.SchoolClass.Name)
            .ThenBy(s => s.User.FullName)
            .ToListAsync();

        // Список классов для выпадающего меню
        ViewBag.Classes = new SelectList(await _db.SchoolClasses.ToListAsync(), "Id", "Name");

        return View(students);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignStudentToClass(int studentId, int classId)
    {
        var student = await _db.Students.FindAsync(studentId);
        if (student != null)
        {
            student.SchoolClassId = classId;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Ученик успешно переведен в класс.";
        }
        return RedirectToAction(nameof(Students));
    }
}