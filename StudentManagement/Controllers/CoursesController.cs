using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Data;
using StudentManagement.Models;
using StudentManagement.ViewModels;

namespace StudentManagement.Controllers;

[Authorize(Roles = "Admin")]
public class CoursesController(ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new CourseListViewModel
        {
            Courses = await dbContext.Courses
                .AsNoTracking()
                .OrderBy(course => course.Department.Name)
                .ThenBy(course => course.Code)
                .Select(course => new CourseListItemViewModel
                {
                    Id = course.Id,
                    Code = course.Code,
                    Name = course.Name,
                    Credits = course.Credits,
                    DepartmentName = course.Department.Name,
                    FacultyName = course.Faculty == null ? null : course.Faculty.FullName,
                    ActiveEnrollmentCount = course.Enrollments.Count(enrollment => enrollment.IsActive)
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new CourseFormViewModel();
        await LoadOptionsAsync(model);
        return View(model);
    }

    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Create(CourseFormViewModel model)
    {
        model.Code = model.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        model.Name = model.Name?.Trim() ?? string.Empty;

        if (await dbContext.Courses.AnyAsync(course => course.Code == model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "This course code is already in use.");
        }

        await ValidateDepartmentAndFacultyAsync(model);
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(model);
            return View(model);
        }

        dbContext.Courses.Add(new Course
        {
            Code = model.Code,
            Name = model.Name,
            Credits = model.Credits,
            DepartmentId = model.DepartmentId,
            FacultyId = model.FacultyId
        });

        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Course created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await BuildDetailsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Enroll(int id, EnrollStudentViewModel model)
    {
        var course = await dbContext.Courses.FindAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Select a valid student to enroll.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var student = await dbContext.Students
            .SingleOrDefaultAsync(item => item.Id == model.StudentId);
        if (student is null || student.DepartmentId != course.DepartmentId)
        {
            TempData["ErrorMessage"] = "The selected student must belong to this course's department.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var enrollment = await dbContext.Enrollments
            .SingleOrDefaultAsync(item => item.StudentId == student.Id && item.CourseId == course.Id);

        if (enrollment is null)
        {
            dbContext.Enrollments.Add(new Enrollment
            {
                StudentId = student.Id,
                CourseId = course.Id,
                EnrolledOn = DateOnly.FromDateTime(DateTime.Today),
                IsActive = true
            });
        }
        else if (!enrollment.IsActive)
        {
            enrollment.IsActive = true;
            enrollment.EnrolledOn = DateOnly.FromDateTime(DateTime.Today);
        }
        else
        {
            TempData["ErrorMessage"] = "This student is already actively enrolled in the course.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Student enrolled successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> DeactivateEnrollment(int id, int studentId)
    {
        var enrollment = await dbContext.Enrollments
            .SingleOrDefaultAsync(item => item.CourseId == id && item.StudentId == studentId);

        if (enrollment is null)
        {
            return NotFound();
        }

        if (!enrollment.IsActive)
        {
            TempData["ErrorMessage"] = "This enrollment is already inactive.";
            return RedirectToAction(nameof(Details), new { id });
        }

        enrollment.IsActive = false;
        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Enrollment marked inactive; attendance and marks history were preserved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var course = await dbContext.Courses.FindAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var model = new CourseFormViewModel
        {
            Id = course.Id,
            Code = course.Code,
            Name = course.Name,
            Credits = course.Credits,
            DepartmentId = course.DepartmentId,
            FacultyId = course.FacultyId
        };

        await LoadOptionsAsync(model);
        return View(model);
    }

    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Edit(int id, CourseFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var course = await dbContext.Courses.FindAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        model.Code = model.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        model.Name = model.Name?.Trim() ?? string.Empty;

        if (await dbContext.Courses.AnyAsync(item => item.Id != id && item.Code == model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "This course code is already in use.");
        }

        await ValidateDepartmentAndFacultyAsync(model);
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(model);
            return View(model);
        }

        course.Code = model.Code;
        course.Name = model.Name;
        course.Credits = model.Credits;
        course.DepartmentId = model.DepartmentId;
        course.FacultyId = model.FacultyId;
        await dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = "Course updated successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var course = await dbContext.Courses
            .AsNoTracking()
            .Include(item => item.Department)
            .Include(item => item.Faculty)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (course is null)
        {
            return NotFound();
        }

        ViewData["HasHistory"] = await dbContext.Enrollments.AnyAsync(item => item.CourseId == id) ||
                                 await dbContext.AttendanceRecords.AnyAsync(item => item.CourseId == id) ||
                                 await dbContext.Marks.AnyAsync(item => item.CourseId == id);
        return View(course);
    }

    [ValidateAntiForgeryToken]
    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var course = await dbContext.Courses.FindAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var hasHistory = await dbContext.Enrollments.AnyAsync(item => item.CourseId == id) ||
                         await dbContext.AttendanceRecords.AnyAsync(item => item.CourseId == id) ||
                         await dbContext.Marks.AnyAsync(item => item.CourseId == id);
        if (hasHistory)
        {
            TempData["ErrorMessage"] = "This course has enrollment or academic history and cannot be deleted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        dbContext.Courses.Remove(course);
        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Course deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<CourseDetailsViewModel?> BuildDetailsAsync(int id)
    {
        var course = await dbContext.Courses
            .AsNoTracking()
            .Include(item => item.Department)
            .Include(item => item.Faculty)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (course is null)
        {
            return null;
        }

        var model = new CourseDetailsViewModel
        {
            Id = course.Id,
            Code = course.Code,
            Name = course.Name,
            Credits = course.Credits,
            DepartmentId = course.DepartmentId,
            DepartmentName = course.Department.Name,
            FacultyId = course.FacultyId,
            FacultyName = course.Faculty?.FullName,
            Students = await dbContext.Enrollments
                .AsNoTracking()
                .Where(enrollment => enrollment.CourseId == id)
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
                .ToListAsync(),
            AvailableStudents = await dbContext.Students
                .AsNoTracking()
                .Where(student => student.DepartmentId == course.DepartmentId)
                .Where(student => !dbContext.Enrollments
                    .Any(enrollment => enrollment.StudentId == student.Id && enrollment.CourseId == id && enrollment.IsActive))
                .OrderBy(student => student.FullName)
                .Select(student => new SelectListItem
                {
                    Value = student.Id.ToString(),
                    Text = $"{student.StudentId} - {student.FullName}"
                })
                .ToListAsync()
        };

        return model;
    }

    private async Task ValidateDepartmentAndFacultyAsync(CourseFormViewModel model)
    {
        var departmentExists = await dbContext.Departments
            .AnyAsync(department => department.Id == model.DepartmentId);
        if (!departmentExists)
        {
            ModelState.AddModelError(nameof(model.DepartmentId), "Select a valid department.");
            return;
        }

        if (model.FacultyId.HasValue)
        {
            var facultyIsInDepartment = await dbContext.Faculties
                .AnyAsync(faculty =>
                    faculty.Id == model.FacultyId.Value &&
                    faculty.DepartmentId == model.DepartmentId);

            if (!facultyIsInDepartment)
            {
                ModelState.AddModelError(nameof(model.FacultyId),
                    "Assigned faculty must belong to the selected department.");
            }
        }
    }

    private async Task LoadOptionsAsync(CourseFormViewModel model)
    {
        model.Departments = await dbContext.Departments
            .AsNoTracking()
            .OrderBy(department => department.Name)
            .Select(department => new SelectListItem
            {
                Value = department.Id.ToString(),
                Text = department.Name
            })
            .ToListAsync();

        model.Faculties = await dbContext.Faculties
            .AsNoTracking()
            .Where(faculty => model.DepartmentId == 0 || faculty.DepartmentId == model.DepartmentId)
            .OrderBy(faculty => faculty.FullName)
            .Select(faculty => new SelectListItem
            {
                Value = faculty.Id.ToString(),
                Text = faculty.FullName
            })
            .ToListAsync();
    }
}
