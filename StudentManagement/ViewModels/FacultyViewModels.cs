using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StudentManagement.ViewModels;

public class FacultyFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Employee ID")]
    public string EmployeeId { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Phone { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [StringLength(100, ErrorMessage = "Initial password cannot exceed 100 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "Temporary password")]
    public string InitialPassword { get; set; } = string.Empty;

    public IEnumerable<SelectListItem> Departments { get; set; } = [];
}

public class FacultyListViewModel
{
    public List<FacultyListItemViewModel> FacultyMembers { get; set; } = [];
}

public class FacultyListItemViewModel
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int AssignedCourseCount { get; set; }
    public bool HasLoginAccount { get; set; }
}

public class FacultyDetailsViewModel
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public bool HasLoginAccount { get; set; }
    public List<CourseListItemViewModel> Courses { get; set; } = [];
}

public class FacultyCourseViewModel
{
    public List<CourseListItemViewModel> Courses { get; set; } = [];
}
