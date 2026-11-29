using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Data;
using StudentManagement.Models;
using StudentManagement.Services;
using StudentManagement.ViewModels;

namespace StudentManagement.Controllers;

[Authorize(Roles = "Admin,Faculty")]
public class AttendanceController(ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new AcademicCourseListViewModel
        {
            Courses = await GetVisibleCourses()
                .OrderBy(course => course.Department.Name)
                .ThenBy(course => course.Code)
                .Select(course => new AcademicCourseItemViewModel
                {
                    Id = course.Id,
                    Code = course.Code,
                    Name = course.Name,
                    DepartmentName = course.Department.Name,
                    FacultyName = course.Faculty == null ? null : course.Faculty.FullName,
                    ActiveEnrollmentCount = course.Enrollments.Count(enrollment => enrollment.IsActive)
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        int id,
        string? search,
        DateOnly? startDate,
        DateOnly? endDate,
        bool? isPresent)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest("Invalid attendance report filters.");
        }

        var course = await FindVisibleCourseAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        return View(await BuildAttendanceReportAsync(course, search, startDate, endDate, isPresent));
    }

    [HttpGet]
    public async Task<IActionResult> Export(
        int id,
        string? search,
        DateOnly? startDate,
        DateOnly? endDate,
        bool? isPresent)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest("Invalid attendance report filters.");
        }

        var course = await FindVisibleCourseAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var model = await BuildAttendanceReportAsync(course, search, startDate, endDate, isPresent);
        if (model.FilterError is not null)
        {
            return BadRequest(model.FilterError);
        }

        var rows = new List<IEnumerable<string?>>
        {
            new[] { "Date", "Student ID", "Student name", "Status" }
        };
        rows.AddRange(model.Records.Select(record => new[]
        {
            record.AttendanceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            record.StudentNumber,
            record.StudentName,
            record.IsPresent ? "Present" : "Absent"
        }));

        return File(
            CsvExport.ToUtf8Bytes(rows),
            "text/csv; charset=utf-8",
            $"attendance-course-{course.Id}.csv");
    }

    [Authorize(Roles = "Faculty")]
    [HttpGet]
    public async Task<IActionResult> Mark(int id, DateOnly? date)
    {
        var course = await FindVisibleCourseAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var attendanceDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        if (attendanceDate > DateOnly.FromDateTime(DateTime.Today))
        {
            TempData["ErrorMessage"] = "Attendance cannot be recorded for a future date.";
            attendanceDate = DateOnly.FromDateTime(DateTime.Today);
        }

        var model = new AttendanceSessionViewModel
        {
            CourseId = course.Id,
            CourseCode = course.Code,
            CourseName = course.Name,
            DepartmentName = course.Department.Name,
            AttendanceDate = attendanceDate
        };

        var activeStudents = await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.CourseId == id && enrollment.IsActive)
            .OrderBy(enrollment => enrollment.Student.FullName)
            .Select(enrollment => new AttendanceEntryViewModel
            {
                StudentId = enrollment.StudentId,
                StudentNumber = enrollment.Student.StudentId,
                FullName = enrollment.Student.FullName,
                Semester = enrollment.Student.Semester
            })
            .ToListAsync();

        var existingRecords = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(record => record.CourseId == id && record.AttendanceDate == attendanceDate)
            .ToDictionaryAsync(record => record.StudentId, record => record.IsPresent);

        foreach (var student in activeStudents)
        {
            if (existingRecords.TryGetValue(student.StudentId, out var isPresent))
            {
                student.IsPresent = isPresent;
            }
        }

        model.Entries = activeStudents;
        return View(model);
    }

    [Authorize(Roles = "Faculty")]
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Mark(int id, AttendanceSessionViewModel model)
    {
        if (id != model.CourseId)
        {
            return BadRequest();
        }

        var course = await FindVisibleCourseAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (model.AttendanceDate > today)
        {
            TempData["ErrorMessage"] = "Attendance cannot be recorded for a future date.";
            return RedirectToAction(nameof(Mark), new { id, date = today });
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "The attendance form is invalid. Reload the roster and try again.";
            return RedirectToAction(nameof(Mark), new
            {
                id,
                date = model.AttendanceDate == default ? today : model.AttendanceDate
            });
        }

        var activeStudentIds = await dbContext.Enrollments
            .Where(enrollment => enrollment.CourseId == id && enrollment.IsActive)
            .Select(enrollment => enrollment.StudentId)
            .ToListAsync();
        var submittedStudentIds = model.Entries.Select(entry => entry.StudentId).ToList();
        if (activeStudentIds.Count == 0 ||
            submittedStudentIds.Count != submittedStudentIds.Distinct().Count() ||
            !activeStudentIds.ToHashSet().SetEquals(submittedStudentIds))
        {
            TempData["ErrorMessage"] = "The active course roster changed or contains invalid students. Reload it before saving.";
            return RedirectToAction(nameof(Mark), new { id, date = model.AttendanceDate });
        }

        var records = await dbContext.AttendanceRecords
            .Where(record => record.CourseId == id && record.AttendanceDate == model.AttendanceDate)
            .ToDictionaryAsync(record => record.StudentId);

        foreach (var entry in model.Entries)
        {
            if (records.TryGetValue(entry.StudentId, out var record))
            {
                record.IsPresent = entry.IsPresent;
            }
            else
            {
                dbContext.AttendanceRecords.Add(new Attendance
                {
                    StudentId = entry.StudentId,
                    CourseId = id,
                    AttendanceDate = model.AttendanceDate,
                    IsPresent = entry.IsPresent
                });
            }
        }

        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Attendance saved for the selected course and date.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private IQueryable<Course> GetVisibleCourses()
    {
        var courses = dbContext.Courses.AsNoTracking();
        if (User.IsInRole("Admin"))
        {
            return courses;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return courses.Where(course =>
            course.Faculty != null && course.Faculty.ApplicationUserId == userId);
    }

    private Task<Course?> FindVisibleCourseAsync(int id)
    {
        var courses = dbContext.Courses
            .Include(course => course.Department)
            .Where(course => course.Id == id);

        if (!User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            courses = courses.Where(course =>
                course.Faculty != null && course.Faculty.ApplicationUserId == userId);
        }

        return courses.SingleOrDefaultAsync();
    }

    private async Task<AttendanceReportViewModel> BuildAttendanceReportAsync(
        Course course,
        string? search,
        DateOnly? startDate,
        DateOnly? endDate,
        bool? isPresent)
    {
        var model = new AttendanceReportViewModel
        {
            CourseId = course.Id,
            CourseCode = course.Code,
            CourseName = course.Name,
            DepartmentName = course.Department.Name,
            Search = search?.Trim(),
            StartDate = startDate,
            EndDate = endDate,
            IsPresent = isPresent
        };

        if (startDate.HasValue && endDate.HasValue && startDate.Value > endDate.Value)
        {
            model.FilterError = "The start date must be on or before the end date.";
            return model;
        }

        var records = dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(record => record.CourseId == course.Id);

        var searchFilter = model.Search;
        if (!string.IsNullOrWhiteSpace(searchFilter))
        {
            records = records.Where(record =>
                record.Student.FullName.Contains(searchFilter) ||
                record.Student.StudentId.Contains(searchFilter));
        }

        if (startDate.HasValue)
        {
            records = records.Where(record => record.AttendanceDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            records = records.Where(record => record.AttendanceDate <= endDate.Value);
        }

        if (isPresent.HasValue)
        {
            records = records.Where(record => record.IsPresent == isPresent.Value);
        }

        model.Records = await records
            .OrderByDescending(record => record.AttendanceDate)
            .ThenBy(record => record.Student.FullName)
            .Select(record => new AttendanceReportRowViewModel
            {
                AttendanceDate = record.AttendanceDate,
                StudentNumber = record.Student.StudentId,
                StudentName = record.Student.FullName,
                IsPresent = record.IsPresent
            })
            .ToListAsync();

        return model;
    }
}
