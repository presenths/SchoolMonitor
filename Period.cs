using System.ComponentModel.DataAnnotations;

namespace SchoolMonitor.Data.Entities;

public class Period
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Name { get; set; } = null!; // "1 четверть", "1 полугодие"

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public bool IsClosed { get; set; } = false;
}