using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models;

public class Department
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<Faculty> Faculties { get; set; } = new List<Faculty>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
