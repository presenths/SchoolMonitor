using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using SchoolMonitor.Models;

namespace SchoolMonitor.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    // Внедряем контекст базы данных через конструктор
    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    [Authorize] // Доступ только для авторизованных пользователей
    public async Task<IActionResult> Index()
    {
        // Получаем данные для статистики (карточек на главной странице)
        ViewBag.TotalStudents = await _db.Students.CountAsync();
        ViewBag.TotalTeachers = await _db.Teachers.CountAsync();
        ViewBag.TotalMarks = await _db.Marks.CountAsync();

        // Узнаем роль текущего пользователя, чтобы показать нужные кнопки
        ViewBag.Role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        return View();
    }

    // Страница конфиденциальности (остается без изменений)
    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}