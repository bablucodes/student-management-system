using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Data;
using StudentManagement.ViewModels;

namespace StudentManagement.Controllers;

[Authorize(Roles = "Faculty")]
public class FacultyCoursesController(ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var facultyId = await dbContext.Faculties
            .Where(faculty => faculty.ApplicationUserId == userId)
            .Select(faculty => (int?)faculty.Id)
            .SingleOrDefaultAsync();

        if (facultyId is null)
        {
            return NotFound("No faculty profile is linked to this account.");
        }

        var model = new FacultyCourseViewModel
        {
            Courses = await dbContext.Courses
                .AsNoTracking()
                .Where(course => course.FacultyId == facultyId)
                .OrderBy(course => course.Code)
                .Select(course => new CourseListItemViewModel
                {
                    Id = course.Id,
                    Code = course.Code,
                    Name = course.Name,
                    Credits = course.Credits,
                    DepartmentName = course.Department.Name,
                    FacultyName = null,
                    ActiveEnrollmentCount = course.Enrollments.Count(enrollment => enrollment.IsActive)
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var course = await dbContext.Courses
            .AsNoTracking()
            .Where(item => item.Id == id && item.Faculty != null &&
                           item.Faculty.ApplicationUserId == userId)
            .Select(item => new
            {
                item.Code,
                item.Name,
                DepartmentName = item.Department.Name,
                Students = item.Enrollments
                    .Where(enrollment => enrollment.IsActive)
                    .OrderBy(enrollment => enrollment.Student.FullName)
                    .Select(enrollment => new CourseStudentViewModel
                    {
                        StudentId = enrollment.StudentId,
                        StudentNumber = enrollment.Student.StudentId,
                        FullName = enrollment.Student.FullName,
                        Email = enrollment.Student.Email,
                        Semester = enrollment.Student.Semester,
                        IsActive = enrollment.IsActive
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync();

        if (course is null)
        {
            return NotFound();
        }

        ViewData["CourseCode"] = course.Code;
        ViewData["CourseName"] = course.Name;
        ViewData["DepartmentName"] = course.DepartmentName;
        return View(course.Students);
    }
}
