using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using StudentManagement.Data;
using StudentManagement.ViewModels;

namespace StudentManagement.Controllers;

[Authorize]
public class DashboardController(ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new DashboardViewModel();

        if (User.IsInRole("Admin"))
        {
            model.RoleName = "Admin";
            model.StudentCount = await dbContext.Students.CountAsync();
            model.FacultyCount = await dbContext.Faculties.CountAsync();
            model.CourseCount = await dbContext.Courses.CountAsync();

            var attendanceCount = await dbContext.AttendanceRecords.CountAsync();
            if (attendanceCount > 0)
            {
                var presentCount = await dbContext.AttendanceRecords
                    .CountAsync(record => record.IsPresent);
                model.AttendanceRate = Math.Round((decimal)presentCount * 100 / attendanceCount, 1);
            }

            model.RecentStudents = await dbContext.Students
                .AsNoTracking()
                .OrderByDescending(student => student.AdmissionDate)
                .ThenByDescending(student => student.Id)
                .Take(6)
                .Select(student => new RecentStudentViewModel
                {
                    Id = student.Id,
                    StudentId = student.StudentId,
                    FullName = student.FullName,
                    DepartmentName = student.Department.Name,
                    AdmissionDate = student.AdmissionDate
                })
                .ToListAsync();
        }
        else if (User.IsInRole("Faculty"))
        {
            model.RoleName = "Faculty";
            var faculty = await dbContext.Faculties
                .AsNoTracking()
                .SingleOrDefaultAsync(item =>
                    item.ApplicationUserId == User.FindFirstValue(ClaimTypes.NameIdentifier));

            if (faculty is not null)
            {
                model.CourseCount = await dbContext.Courses.CountAsync(course => course.FacultyId == faculty.Id);
            }
        }
        else if (User.IsInRole("Student"))
        {
            model.RoleName = "Student";
            var student = await dbContext.Students
                .AsNoTracking()
                .SingleOrDefaultAsync(item =>
                    item.ApplicationUserId == User.FindFirstValue(ClaimTypes.NameIdentifier));

            if (student is not null)
            {
                model.CurrentSemester = student.Semester;
                model.EnrolledCourseCount = await dbContext.Enrollments
                    .CountAsync(enrollment => enrollment.StudentId == student.Id && enrollment.IsActive);

                var attendanceTotal = await dbContext.AttendanceRecords
                    .CountAsync(record => record.StudentId == student.Id);
                if (attendanceTotal > 0)
                {
                    var attendancePresent = await dbContext.AttendanceRecords
                        .CountAsync(record => record.StudentId == student.Id && record.IsPresent);
                    model.AttendanceRate = Math.Round((decimal)attendancePresent * 100 / attendanceTotal, 1);
                }

                model.AverageMark = await dbContext.Marks
                    .Where(mark => mark.StudentId == student.Id)
                    .Select(mark => (decimal?)((mark.InternalMarks + mark.ExaminationMarks) * 100 / mark.MaximumMarks))
                    .AverageAsync();
            }
        }
        else
        {
            return Forbid();
        }

        return View(model);
    }
}
