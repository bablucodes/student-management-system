using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentManagement.Models;

public class Student
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string StudentId { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Phone { get; set; }

    [Required, StringLength(20)]
    public string Gender { get; set; } = string.Empty;

    public DateOnly DateOfBirth { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    [Range(1, 8)]
    public int Semester { get; set; }

    public DateOnly AdmissionDate { get; set; }

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    [StringLength(450)]
    public string? ApplicationUserId { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Attendance> AttendanceRecords { get; set; } = new List<Attendance>();
    public ICollection<Mark> Marks { get; set; } = new List<Mark>();
}
