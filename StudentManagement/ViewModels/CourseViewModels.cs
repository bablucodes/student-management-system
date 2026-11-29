using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StudentManagement.ViewModels;

public class CourseFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Course code")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Course name")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 10)]
    public int Credits { get; set; } = 3;

    [Range(1, int.MaxValue, ErrorMessage = "Select a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Display(Name = "Assigned faculty")]
    public int? FacultyId { get; set; }

    public IEnumerable<SelectListItem> Departments { get; set; } = [];
    public IEnumerable<SelectListItem> Faculties { get; set; } = [];
}

public class CourseListViewModel
{
    public List<CourseListItemViewModel> Courses { get; set; } = [];
}

public class CourseListItemViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? FacultyName { get; set; }
    public int ActiveEnrollmentCount { get; set; }
}

public class CourseDetailsViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int? FacultyId { get; set; }
    public string? FacultyName { get; set; }
    public List<CourseStudentViewModel> Students { get; set; } = [];
    public IEnumerable<SelectListItem> AvailableStudents { get; set; } = [];
}

public class CourseStudentViewModel
{
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Semester { get; set; }
    public bool IsActive { get; set; }
}

public class EnrollStudentViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Select a student.")]
    [Display(Name = "Student")]
    public int StudentId { get; set; }
}
