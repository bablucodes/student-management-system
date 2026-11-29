using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models;

public class Faculty
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string EmployeeId { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Phone { get; set; }

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    [StringLength(450)]
    public string? ApplicationUserId { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
