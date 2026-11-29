using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Models;

public class Mark
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public Enrollment Enrollment { get; set; } = null!;

    [Range(0, 100)]
    public decimal InternalMarks { get; set; }

    [Range(0, 100)]
    public decimal ExaminationMarks { get; set; }

    [Range(1, 100)]
    public decimal MaximumMarks { get; set; } = 100;
}
