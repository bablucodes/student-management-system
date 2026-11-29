using System.ComponentModel.DataAnnotations;

namespace StudentManagement.ViewModels;

public class AcademicCourseListViewModel
{
    public List<AcademicCourseItemViewModel> Courses { get; set; } = [];
}

public class AcademicCourseItemViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? FacultyName { get; set; }
    public int ActiveEnrollmentCount { get; set; }
}

public class AttendanceSessionViewModel
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateOnly AttendanceDate { get; set; }
    public List<AttendanceEntryViewModel> Entries { get; set; } = [];
}

public class AttendanceEntryViewModel
{
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int Semester { get; set; }
    public bool IsPresent { get; set; }
}

public class AttendanceReportViewModel
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? Search { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool? IsPresent { get; set; }
    public string? FilterError { get; set; }
    public List<AttendanceReportRowViewModel> Records { get; set; } = [];
    public int PresentCount => Records.Count(record => record.IsPresent);
    public int AbsentCount => Records.Count - PresentCount;
    public decimal AttendanceRate => Records.Count == 0
        ? 0
        : Math.Round((decimal)PresentCount * 100 / Records.Count, 1);
}

public class AttendanceReportRowViewModel
{
    public DateOnly AttendanceDate { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public bool IsPresent { get; set; }
}

public class CourseMarksViewModel
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public string? Search { get; set; }
    public bool? HasMarks { get; set; }
    public List<CourseMarkStudentViewModel> Students { get; set; } = [];
    public int MarkedStudentCount => Students.Count(student => student.HasMarks);
}

public class CourseMarkStudentViewModel
{
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int Semester { get; set; }
    public bool IsActive { get; set; }
    public bool HasMarks { get; set; }
    public decimal InternalMarks { get; set; }
    public decimal ExaminationMarks { get; set; }
    public decimal MaximumMarks { get; set; } = 100;
    public decimal? Percentage => HasMarks
        ? Math.Round((InternalMarks + ExaminationMarks) * 100 / MaximumMarks, 1)
        : null;
}

public class MarkEntryViewModel : IValidatableObject
{
    public int CourseId { get; set; }
    public int StudentId { get; set; }

    [Range(typeof(decimal), "0", "100", ErrorMessage = "Internal marks must be between 0 and 100.")]
    [Display(Name = "Internal marks")]
    public decimal InternalMarks { get; set; }

    [Range(typeof(decimal), "0", "100", ErrorMessage = "Examination marks must be between 0 and 100.")]
    [Display(Name = "Examination marks")]
    public decimal ExaminationMarks { get; set; }

    [Range(typeof(decimal), "1", "100", ErrorMessage = "Maximum marks must be between 1 and 100.")]
    [Display(Name = "Maximum marks")]
    public decimal MaximumMarks { get; set; } = 100;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (InternalMarks > MaximumMarks || ExaminationMarks > MaximumMarks)
        {
            yield return new ValidationResult(
                "Each mark component cannot exceed the maximum marks.",
                [nameof(InternalMarks), nameof(ExaminationMarks), nameof(MaximumMarks)]);
        }

        if (InternalMarks + ExaminationMarks > MaximumMarks)
        {
            yield return new ValidationResult(
                "Internal and examination marks together cannot exceed the maximum marks.",
                [nameof(InternalMarks), nameof(ExaminationMarks), nameof(MaximumMarks)]);
        }
    }
}

public class StudentAttendanceViewModel
{
    public int PresentCount { get; set; }
    public int TotalCount { get; set; }
    public decimal? AttendanceRate => TotalCount == 0
        ? null
        : Math.Round((decimal)PresentCount * 100 / TotalCount, 1);
    public List<StudentAttendanceRecordViewModel> Records { get; set; } = [];
}

public class StudentAttendanceRecordViewModel
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public DateOnly AttendanceDate { get; set; }
    public bool IsPresent { get; set; }
}

public class StudentMarksViewModel
{
    public List<StudentMarkResultViewModel> Results { get; set; } = [];
    public decimal? AveragePercentage => Results.Count == 0
        ? null
        : Math.Round(Results.Average(result => result.Percentage), 1);
}

public class StudentMarkResultViewModel
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public decimal InternalMarks { get; set; }
    public decimal ExaminationMarks { get; set; }
    public decimal MaximumMarks { get; set; }
    public decimal TotalMarks => InternalMarks + ExaminationMarks;
    public decimal Percentage => Math.Round(TotalMarks * 100 / MaximumMarks, 1);
}
