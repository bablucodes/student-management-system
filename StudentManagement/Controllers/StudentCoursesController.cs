using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Data;
using StudentManagement.ViewModels;

namespace StudentManagement.Controllers;

[Authorize(Roles = "Student")]
public class StudentCoursesController(ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var studentId = await dbContext.Students
            .Where(student => student.ApplicationUserId == userId)
            .Select(student => (int?)student.Id)
            .SingleOrDefaultAsync();

        if (studentId is null)
        {
            return NotFound("No student profile is linked to this account.");
        }

        var model = new FacultyCourseViewModel
        {
            Courses = await dbContext.Enrollments
                .AsNoTracking()
                .Where(enrollment => enrollment.StudentId == studentId && enrollment.IsActive)
                .OrderBy(enrollment => enrollment.Course.Code)
                .Select(enrollment => new CourseListItemViewModel
                {
                    Id = enrollment.CourseId,
                    Code = enrollment.Course.Code,
                    Name = enrollment.Course.Name,
                    Credits = enrollment.Course.Credits,
                    DepartmentName = enrollment.Course.Department.Name,
                    FacultyName = enrollment.Course.Faculty == null
                        ? null
                        : enrollment.Course.Faculty.FullName,
                    ActiveEnrollmentCount = 0
                })
                .ToListAsync()
        };

        return View(model);
    }
}
