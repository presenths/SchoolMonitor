using Microsoft.AspNetCore.Mvc.Rendering;
using SchoolMonitor.Data.Entities;

namespace SchoolMonitor.Models;

public class MarksFilterViewModel
{
    // Списки для выпадающих меню
    public SelectList? Subjects { get; set; }
    public SelectList? Classes { get; set; }
    public SelectList? Periods { get; set; }

    // Выбранные значения
    public int? SelectedSubjectId { get; set; }
    public int? SelectedClassId { get; set; }
    public int? SelectedPeriodId { get; set; }

    // Сами оценки
    public IEnumerable<Mark> Marks { get; set; } = new List<Mark>();
}