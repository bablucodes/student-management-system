using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models;

public class Attendance
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public DateOnly AttendanceDate { get; set; }

    [Required]
    public bool IsPresent { get; set; }

    public Enrollment Enrollment { get; set; } = null!;
}
