using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using SchoolMonitor.Models;
using System.Security.Claims;

namespace SchoolMonitor.Controllers;

[Authorize(Roles = "Admin,Teacher,ClassTeacher")]
public class ReportsController : Controller
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? classId)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        // Получаем список классов для выпадающего списка (только разрешенные)
        var classesQuery = _db.SchoolClasses.AsQueryable();
        List<int> allowedClassIds = new List<int>();

        if (teacher != null && !isAdmin)
        {
            // Находим все классы, где учитель ведет уроки
            var allowed = await _db.TeacherSubjectClasses
                .Where(t => t.TeacherId == teacher.Id)
                .Select(t => t.SchoolClassId)
                .Distinct()
                .ToListAsync();

            allowedClassIds = allowed;
            classesQuery = classesQuery.Where(c => allowedClassIds.Contains(c.Id));
        }

        ViewBag.Classes = new SelectList(await classesQuery.ToListAsync(), "Id", "Name", classId);
        ViewBag.SelectedClassId = classId;

        // Базовый запрос по ученикам
        var studentsQuery = _db.Students
            .Include(s => s.User)
            .Include(s => s.SchoolClass)
            .AsQueryable();

        // ОГРАНИЧЕНИЕ: Если это учитель, он видит только учеников своих классов
        if (teacher != null && !isAdmin)
        {
            studentsQuery = studentsQuery.Where(s => allowedClassIds.Contains(s.SchoolClassId));
        }

        // Применяем фильтр по конкретному классу из выпадающего списка
        if (classId.HasValue)
        {
            studentsQuery = studentsQuery.Where(s => s.SchoolClassId == classId);
        }

        var model = new ReportsViewModel();

        // 1. ОТЧЕТ ПО ОЦЕНКАМ
        model.MarksReport = await studentsQuery
            .Select(s => new
            {
                StudentName = s.User.FullName,
                ClassName = s.SchoolClass.Name,
                AvgMark = s.Marks.Any() ? Math.Round(s.Marks.Average(m => m.Value), 2) : 0,
                CountMarks = s.Marks.Count(),
                Quality = s.Marks.Any()
                    ? Math.Round((double)s.Marks.Count(m => m.Value >= 4) / s.Marks.Count() * 100, 1)
                    : 0
            })
            .OrderByDescending(s => s.AvgMark)
            .ToListAsync<dynamic>();

        // 2. ОТЧЕТ ПО ПОСЕЩАЕМОСТИ
        model.AttendanceReport = await studentsQuery
            .Select(s => new AttendanceReportItem
            {
                StudentName = s.User.FullName,
                ClassName = s.SchoolClass.Name,
                TotalLessons = s.Attendances.Count(),
                Present = s.Attendances.Count(a => a.Status == "Present"),
                AbsentRespectful = s.Attendances.Count(a => a.Status == "AbsentRespectful"),
                AbsentUnexcused = s.Attendances.Count(a => a.Status == "AbsentUnexcused"),
                Late = s.Attendances.Count(a => a.Status == "Late"),
                AttendanceRate = s.Attendances.Any()
                    ? Math.Round((double)(s.Attendances.Count(a => a.Status == "Present" || a.Status == "Late")) / s.Attendances.Count() * 100, 1)
                    : 0
            })
            .OrderByDescending(s => s.AttendanceRate)
            .ToListAsync();

        return View(model);
    }

    // ЭКСПОРТ В EXCEL (с учетом фильтра по классу и роли)
    public async Task<IActionResult> ExportToExcel(int? classId)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
        var isAdmin = User.IsInRole("Admin");

        var studentsQuery = _db.Students.Include(s => s.User).Include(s => s.SchoolClass).AsQueryable();
        List<int> allowedClassIds = new List<int>();

        if (teacher != null && !isAdmin)
        {
            var allowed = await _db.TeacherSubjectClasses
                .Where(t => t.TeacherId == teacher.Id)
                .Select(t => t.SchoolClassId)
                .Distinct()
                .ToListAsync();

            allowedClassIds = allowed;
            studentsQuery = studentsQuery.Where(s => allowedClassIds.Contains(s.SchoolClassId));
        }

        if (classId.HasValue)
        {
            studentsQuery = studentsQuery.Where(s => s.SchoolClassId == classId);
        }

        var marksReport = await studentsQuery
            .Select(s => new
            {
                StudentName = s.User.FullName,
                ClassName = s.SchoolClass.Name,
                AvgMark = s.Marks.Any() ? Math.Round(s.Marks.Average(m => m.Value), 2) : 0,
                CountMarks = s.Marks.Count(),
                Quality = s.Marks.Any() ? Math.Round((double)s.Marks.Count(m => m.Value >= 4) / s.Marks.Count() * 100, 1) : 0
            })
            .OrderByDescending(s => s.AvgMark)
            .ToListAsync<dynamic>();

        var attendanceReport = await studentsQuery
            .Select(s => new AttendanceReportItem
            {
                StudentName = s.User.FullName,
                ClassName = s.SchoolClass.Name,
                TotalLessons = s.Attendances.Count(),
                Present = s.Attendances.Count(a => a.Status == "Present"),
                AbsentRespectful = s.Attendances.Count(a => a.Status == "AbsentRespectful"),
                AbsentUnexcused = s.Attendances.Count(a => a.Status == "AbsentUnexcused"),
                Late = s.Attendances.Count(a => a.Status == "Late"),
                AttendanceRate = s.Attendances.Any() ? Math.Round((double)(s.Attendances.Count(a => a.Status == "Present" || a.Status == "Late")) / s.Attendances.Count() * 100, 1) : 0
            })
            .OrderByDescending(s => s.AttendanceRate)
            .ToListAsync();

        using var workbook = new XLWorkbook();

        // Лист 1: Успеваемость
        var ws1 = workbook.Worksheets.Add("Успеваемость");
        ws1.Cell(1, 1).Value = "Ученик"; ws1.Cell(1, 2).Value = "Класс"; ws1.Cell(1, 3).Value = "Оценок"; ws1.Cell(1, 4).Value = "Средний балл"; ws1.Cell(1, 5).Value = "Качество знаний (%)";
        ws1.Range("A1:E1").Style.Font.Bold = true; ws1.Range("A1:E1").Style.Fill.BackgroundColor = XLColor.LightGray;
        int r1 = 2;
        foreach (var item in marksReport)
        {
            ws1.Cell(r1, 1).Value = item.StudentName; ws1.Cell(r1, 2).Value = item.ClassName;
            ws1.Cell(r1, 3).Value = item.CountMarks; ws1.Cell(r1, 4).Value = item.AvgMark; ws1.Cell(r1, 5).Value = item.Quality;
            r1++;
        }
        ws1.Columns().AdjustToContents();

        // Лист 2: Посещаемость
        var ws2 = workbook.Worksheets.Add("Посещаемость");
        ws2.Cell(1, 1).Value = "Ученик"; ws2.Cell(1, 2).Value = "Класс"; ws2.Cell(1, 3).Value = "Всего уроков";
        ws2.Cell(1, 4).Value = "Присутствовал"; ws2.Cell(1, 5).Value = "Уважительный"; ws2.Cell(1, 6).Value = "Неуважительный"; ws2.Cell(1, 7).Value = "Опоздал"; ws2.Cell(1, 8).Value = "Посещаемость (%)";
        ws2.Range("A1:H1").Style.Font.Bold = true; ws2.Range("A1:H1").Style.Fill.BackgroundColor = XLColor.LightGray;
        int r2 = 2;
        foreach (var item in attendanceReport)
        {
            ws2.Cell(r2, 1).Value = item.StudentName; ws2.Cell(r2, 2).Value = item.ClassName;
            ws2.Cell(r2, 3).Value = item.TotalLessons; ws2.Cell(r2, 4).Value = item.Present;
            ws2.Cell(r2, 5).Value = item.AbsentRespectful; ws2.Cell(r2, 6).Value = item.AbsentUnexcused;
            ws2.Cell(r2, 7).Value = item.Late; ws2.Cell(r2, 8).Value = item.AttendanceRate;
            r2++;
        }
        ws2.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Отчет_{DateTime.Now:dd_MM_yyyy}.xlsx");
    }
}