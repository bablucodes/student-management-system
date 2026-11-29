using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Data;
using StudentManagement.ViewModels;

namespace StudentManagement.Controllers;

[Authorize(Roles = "Student")]
public class StudentAcademicController(ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Attendance()
    {
        var studentId = await FindStudentIdAsync();
        if (studentId is null)
        {
            return NotFound("No student profile is linked to this account.");
        }

        var records = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(record => record.StudentId == studentId)
            .OrderByDescending(record => record.AttendanceDate)
            .ThenBy(record => record.Course.Code)
            .Select(record => new StudentAttendanceRecordViewModel
            {
                CourseCode = record.Course.Code,
                CourseName = record.Course.Name,
                AttendanceDate = record.AttendanceDate,
                IsPresent = record.IsPresent
            })
            .ToListAsync();

        var model = new StudentAttendanceViewModel
        {
            PresentCount = records.Count(record => record.IsPresent),
            TotalCount = records.Count,
            Records = records
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Marks()
    {
        var studentId = await FindStudentIdAsync();
        if (studentId is null)
        {
            return NotFound("No student profile is linked to this account.");
        }

        var model = new StudentMarksViewModel
        {
            Results = await dbContext.Marks
                .AsNoTracking()
                .Where(mark => mark.StudentId == studentId)
                .OrderBy(mark => mark.Course.Code)
                .Select(mark => new StudentMarkResultViewModel
                {
                    CourseCode = mark.Course.Code,
                    CourseName = mark.Course.Name,
                    InternalMarks = mark.InternalMarks,
                    ExaminationMarks = mark.ExaminationMarks,
                    MaximumMarks = mark.MaximumMarks
                })
                .ToListAsync()
        };

        return View(model);
    }

    private Task<int?> FindStudentIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return dbContext.Students
            .Where(student => student.ApplicationUserId == userId)
            .Select(student => (int?)student.Id)
            .SingleOrDefaultAsync();
    }
}
