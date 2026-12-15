using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using SchoolMonitor.Data.Entities;
using System.Security.Claims;

namespace SchoolMonitor.Controllers;

[Authorize(Roles = "ClassTeacher,Admin")]
public class ClassTeacherController : Controller
{
    private readonly AppDbContext _db;

    public ClassTeacherController(AppDbContext db) => _db = db;

    public async Task<IActionResult> MyClass()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);

        // Если это не админ и не найден профиль учителя - запрещаем
        if (teacher == null && !User.IsInRole("Admin"))
            return Forbid();

        // Ищем класс, где текущий учитель является классным руководителем
        // (Для админа, если он не классрук, покажем первый класс или ошибку)
        var myClass = await _db.SchoolClasses
            .FirstOrDefaultAsync(c => c.ClassTeacherId == (teacher != null ? teacher.Id : -1));

        if (myClass == null)
        {
            ViewBag.Error = "Вы не являетесь классным руководителем ни одного класса.";
            return View(new List<Student>());
        }

        // Загружаем учеников этого класса вместе с их Пользователями, Оценками (и Предметами) и Посещаемостью
        var students = await _db.Students
            .Include(s => s.User)
            .Include(s => s.Marks).ThenInclude(m => m.Subject) // Обязательно подгружаем предметы для оценок
            .Include(s => s.Attendances)
            .Where(s => s.SchoolClassId == myClass.Id)
            .ToListAsync();

        ViewBag.ClassName = myClass.Name;

        // Передаем список учеников в представление
        return View(students);
    }
}