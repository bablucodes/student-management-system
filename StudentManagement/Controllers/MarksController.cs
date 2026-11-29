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
public class MarksController(ApplicationDbContext dbContext) : Controller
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
    public async Task<IActionResult> Details(int id, string? search, bool? hasMarks)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest("Invalid marks report filters.");
        }

        var course = await FindVisibleCourseAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        return View(await BuildMarksReportAsync(course, search, hasMarks));
    }

    [HttpGet]
    public async Task<IActionResult> Export(int id, string? search, bool? hasMarks)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest("Invalid marks report filters.");
        }

        var course = await FindVisibleCourseAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var model = await BuildMarksReportAsync(course, search, hasMarks);
        var rows = new List<IEnumerable<string?>>
        {
            new[]
            {
                "Student ID", "Student name", "Semester", "Enrollment",
                "Internal marks", "Examination marks", "Maximum marks", "Total", "Percentage"
            }
        };
        rows.AddRange(model.Students.Select(student => new[]
        {
            student.StudentNumber,
            student.FullName,
            student.Semester.ToString(CultureInfo.InvariantCulture),
            student.IsActive ? "Active" : "Inactive",
            student.HasMarks ? student.InternalMarks.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty,
            student.HasMarks ? student.ExaminationMarks.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty,
            student.HasMarks ? student.MaximumMarks.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty,
            student.HasMarks
                ? (student.InternalMarks + student.ExaminationMarks).ToString("0.##", CultureInfo.InvariantCulture)
                : string.Empty,
            student.Percentage?.ToString("0.#", CultureInfo.InvariantCulture) ?? string.Empty
        }));

        return File(
            CsvExport.ToUtf8Bytes(rows),
            "text/csv; charset=utf-8",
            $"marks-course-{course.Id}.csv");
    }

    private async Task<CourseMarksViewModel> BuildMarksReportAsync(
        Course course,
        string? search,
        bool? hasMarks)
    {
        search = search?.Trim();
        var enrollmentsQuery = dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.CourseId == course.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            enrollmentsQuery = enrollmentsQuery.Where(enrollment =>
                enrollment.Student.FullName.Contains(search) ||
                enrollment.Student.StudentId.Contains(search));
        }

        if (hasMarks == true)
        {
            enrollmentsQuery = enrollmentsQuery.Where(enrollment => dbContext.Marks.Any(mark =>
                mark.CourseId == enrollment.CourseId && mark.StudentId == enrollment.StudentId));
        }
        else if (hasMarks == false)
        {
            enrollmentsQuery = enrollmentsQuery.Where(enrollment => !dbContext.Marks.Any(mark =>
                mark.CourseId == enrollment.CourseId && mark.StudentId == enrollment.StudentId));
        }

        var enrollments = await enrollmentsQuery
            .OrderBy(enrollment => enrollment.Student.FullName)
            .Select(enrollment => new
            {
                enrollment.StudentId,
                enrollment.IsActive,
                StudentNumber = enrollment.Student.StudentId,
                enrollment.Student.FullName,
                enrollment.Student.Semester
            })
            .ToListAsync();

        var studentIds = enrollments.Select(enrollment => enrollment.StudentId).ToList();
        var marks = await dbContext.Marks
            .AsNoTracking()
            .Where(mark => mark.CourseId == course.Id && studentIds.Contains(mark.StudentId))
            .ToDictionaryAsync(mark => mark.StudentId);

        return new CourseMarksViewModel
        {
            CourseId = course.Id,
            CourseCode = course.Code,
            CourseName = course.Name,
            DepartmentName = course.Department.Name,
            IsAdmin = User.IsInRole("Admin"),
            Search = search?.Trim(),
            HasMarks = hasMarks,
            Students = enrollments.Select(enrollment =>
            {
                var hasSavedMarks = marks.TryGetValue(enrollment.StudentId, out var mark);
                return new CourseMarkStudentViewModel
                {
                    StudentId = enrollment.StudentId,
                    StudentNumber = enrollment.StudentNumber,
                    FullName = enrollment.FullName,
                    Semester = enrollment.Semester,
                    IsActive = enrollment.IsActive,
                    HasMarks = hasSavedMarks,
                    InternalMarks = hasSavedMarks ? mark!.InternalMarks : 0,
                    ExaminationMarks = hasSavedMarks ? mark!.ExaminationMarks : 0,
                    MaximumMarks = hasSavedMarks ? mark!.MaximumMarks : 100
                };
            }).ToList()
        };
    }

    [Authorize(Roles = "Faculty")]
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Save(MarkEntryViewModel model)
    {
        var course = await FindVisibleCourseAsync(model.CourseId);
        if (course is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            var validationErrors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .Distinct();
            TempData["ErrorMessage"] = string.Join(" ", validationErrors);
            if (string.IsNullOrWhiteSpace(TempData["ErrorMessage"] as string))
            {
                TempData["ErrorMessage"] = "Enter valid marks before saving.";
            }

            return RedirectToAction(nameof(Details), new { id = model.CourseId });
        }

        var isActiveEnrollment = await dbContext.Enrollments.AnyAsync(enrollment =>
            enrollment.CourseId == model.CourseId &&
            enrollment.StudentId == model.StudentId &&
            enrollment.IsActive);
        if (!isActiveEnrollment)
        {
            return NotFound();
        }

        var mark = await dbContext.Marks.SingleOrDefaultAsync(item =>
            item.CourseId == model.CourseId && item.StudentId == model.StudentId);
        if (mark is null)
        {
            dbContext.Marks.Add(new Mark
            {
                CourseId = model.CourseId,
                StudentId = model.StudentId,
                InternalMarks = model.InternalMarks,
                ExaminationMarks = model.ExaminationMarks,
                MaximumMarks = model.MaximumMarks
            });
        }
        else
        {
            mark.InternalMarks = model.InternalMarks;
            mark.ExaminationMarks = model.ExaminationMarks;
            mark.MaximumMarks = model.MaximumMarks;
        }

        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Marks saved successfully.";
        return RedirectToAction(nameof(Details), new { id = model.CourseId });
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
}
