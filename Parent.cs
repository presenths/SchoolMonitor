using System.ComponentModel.DataAnnotations;

namespace SchoolMonitor.Data.Entities;

public class Parent
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    [MaxLength(20)]
    public string? Phone { get; set; }

    public ICollection<ParentStudent> Children { get; set; } = new List<ParentStudent>();
}