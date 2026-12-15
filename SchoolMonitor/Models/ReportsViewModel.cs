using SchoolMonitor.Data.Entities;

namespace SchoolMonitor.Models;

public class ReportsViewModel
{
    // Данные для отчета по оценкам
    public List<dynamic> MarksReport { get; set; } = new List<dynamic>();

    // Данные для отчета по посещаемости
    public List<AttendanceReportItem> AttendanceReport { get; set; } = new List<AttendanceReportItem>();
}

// Вспомогательный класс для строки отчета по посещаемости
public class AttendanceReportItem
{
    public string StudentName { get; set; } = null!;
    public string ClassName { get; set; } = null!;
    public int TotalLessons { get; set; }
    public int Present { get; set; }
    public int AbsentRespectful { get; set; } // По уважительной (У)
    public int AbsentUnexcused { get; set; }  // Без уважительной (Н)
    public int Late { get; set; }             // Опоздал (О)
    public double AttendanceRate { get; set; } // Процент посещения
}