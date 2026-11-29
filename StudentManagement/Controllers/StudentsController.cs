using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Data;
using StudentManagement.Models;
using StudentManagement.Services;
using StudentManagement.ViewModels;

namespace StudentManagement.Controllers;

[Authorize]
public class StudentsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        int? departmentId,
        int? semester,
        int page = 1)
    {
        const int pageSize = 10;
        page = Math.Max(page, 1);
        search = search?.Trim();

        var students = FilterStudents(search, departmentId, semester);

        var totalCount = await students.CountAsync();
        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        if (totalPages > 0)
        {
            page = Math.Min(page, totalPages);
        }

        var model = new StudentListViewModel
        {
            Search = search,
            DepartmentId = departmentId,
            Semester = semester,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Departments = await DepartmentOptionsAsync(),
            Students = await students
                .OrderBy(student => student.FullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(student => new StudentListItemViewModel
                {
                    Id = student.Id,
                    StudentId = student.StudentId,
                    FullName = student.FullName,
                    Email = student.Email,
                    DepartmentName = student.Department.Name,
                    Semester = student.Semester,
                    AdmissionDate = student.AdmissionDate
                })
                .ToListAsync()
        };

        return View(model);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Export(string? search, int? departmentId, int? semester)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest("Invalid student report filters.");
        }

        search = search?.Trim();
        var students = await FilterStudents(search, departmentId, semester)
            .OrderBy(student => student.FullName)
            .Select(student => new
            {
                student.StudentId,
                student.FullName,
                student.Email,
                DepartmentName = student.Department.Name,
                student.Semester,
                student.AdmissionDate
            })
            .ToListAsync();

        var rows = new List<IEnumerable<string?>>
        {
            new[] { "Student ID", "Full name", "Email", "Department", "Semester", "Admission date" }
        };
        rows.AddRange(students.Select(student => new[]
        {
            student.StudentId,
            student.FullName,
            student.Email,
            student.DepartmentName,
            student.Semester.ToString(CultureInfo.InvariantCulture),
            student.AdmissionDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        }));

        return File(CsvExport.ToUtf8Bytes(rows), "text/csv; charset=utf-8", "student-report.csv");
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new StudentFormViewModel();
        await LoadDepartmentsAsync(model);
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Create(StudentFormViewModel model)
    {
        model.StudentId = model.StudentId?.Trim() ?? string.Empty;
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;

        if (await dbContext.Students.AnyAsync(student => student.StudentId == model.StudentId))
        {
            ModelState.AddModelError(nameof(model.StudentId), "This student ID is already in use.");
        }

        if (await dbContext.Students.AnyAsync(student => student.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "A student already exists with this email.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        dbContext.Students.Add(ToStudent(model));
        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Student record created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var student = await dbContext.Students
            .AsNoTracking()
            .Include(item => item.Department)
            .Include(item => item.Enrollments)
                .ThenInclude(enrollment => enrollment.Course)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (student is null)
        {
            return NotFound();
        }

        if (!User.IsInRole("Admin") &&
            !string.Equals(student.ApplicationUserId, User.FindFirstValue(ClaimTypes.NameIdentifier),
                StringComparison.Ordinal))
        {
            return Forbid();
        }

        return View(student);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var student = await dbContext.Students.FindAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        var model = FromStudent(student);
        await LoadDepartmentsAsync(model);
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Edit(int id, StudentFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        model.StudentId = model.StudentId?.Trim() ?? string.Empty;
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;

        var student = await dbContext.Students.FindAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        if (await dbContext.Students.AnyAsync(item => item.Id != id && item.StudentId == model.StudentId))
        {
            ModelState.AddModelError(nameof(model.StudentId), "This student ID is already in use.");
        }

        if (await dbContext.Students.AnyAsync(item => item.Id != id && item.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "A student already exists with this email.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        student.StudentId = model.StudentId;
        student.FullName = model.FullName;
        student.Email = model.Email;
        student.Phone = model.Phone;
        student.Gender = model.Gender;
        student.DateOfBirth = model.DateOfBirth;
        student.Address = model.Address;
        student.Semester = model.Semester;
        student.AdmissionDate = model.AdmissionDate;
        student.DepartmentId = model.DepartmentId;

        if (student.ApplicationUserId is not null)
        {
            var user = await userManager.FindByIdAsync(student.ApplicationUserId);
            if (user is not null)
            {
                user.FullName = student.FullName;
                user.Email = student.Email;
                user.UserName = student.Email;
                user.NormalizedEmail = student.Email.ToUpperInvariant();
                user.NormalizedUserName = student.Email.ToUpperInvariant();
                var updateResult = await userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    foreach (var error in updateResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    await LoadDepartmentsAsync(model);
                    return View(model);
                }
            }
        }

        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Student record updated successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await dbContext.Students
            .AsNoTracking()
            .Include(item => item.Department)
            .SingleOrDefaultAsync(item => item.Id == id);

        return student is null ? NotFound() : View(student);
    }

    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var student = await dbContext.Students
            .SingleOrDefaultAsync(item => item.Id == id);

        if (student is null)
        {
            return NotFound();
        }

        if (await dbContext.Enrollments.AnyAsync(enrollment => enrollment.StudentId == id))
        {
            TempData["ErrorMessage"] = "This student has course enrollments and cannot be deleted yet.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        if (!string.IsNullOrEmpty(student.ApplicationUserId))
        {
            var user = await userManager.FindByIdAsync(student.ApplicationUserId);
            if (user is not null)
            {
                var result = await userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    TempData["ErrorMessage"] = "The linked login could not be removed; the student record was kept.";
                    return RedirectToAction(nameof(Details), new { id });
                }
            }
        }

        dbContext.Students.Remove(student);
        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] = "Student record and linked login deleted.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Student")]
    [HttpGet]
    public async Task<IActionResult> MyProfile()
    {
        var student = await GetCurrentStudentAsync();
        return student is null ? NotFound() : View(ToProfile(student));
    }

    [Authorize(Roles = "Student")]
    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> MyProfile(StudentProfileViewModel model)
    {
        var student = await GetCurrentStudentAsync();
        if (student is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            var invalidModel = ToProfile(student);
            invalidModel.Phone = model.Phone;
            invalidModel.Address = model.Address;
            return View(invalidModel);
        }

        student.Phone = model.Phone?.Trim();
        student.Address = model.Address?.Trim();
        await dbContext.SaveChangesAsync();
        TempData["SuccessMessage"] = "Your permitted profile details have been updated.";
        return RedirectToAction(nameof(MyProfile));
    }

    private async Task<Student?> GetCurrentStudentAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return null;
        }

        return await dbContext.Students
            .Include(student => student.Department)
            .SingleOrDefaultAsync(student => student.ApplicationUserId == userId);
    }

    private async Task<IEnumerable<SelectListItem>> DepartmentOptionsAsync()
    {
        return await dbContext.Departments
            .AsNoTracking()
            .OrderBy(department => department.Name)
            .Select(department => new SelectListItem
            {
                Value = department.Id.ToString(),
                Text = department.Name
            })
            .ToListAsync();
    }

    private IQueryable<Student> FilterStudents(string? search, int? departmentId, int? semester)
    {
        var students = dbContext.Students
            .AsNoTracking()
            .Include(student => student.Department)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            students = students.Where(student =>
                student.FullName.Contains(search) ||
                student.StudentId.Contains(search) ||
                student.Email.Contains(search));
        }

        if (departmentId.HasValue)
        {
            students = students.Where(student => student.DepartmentId == departmentId.Value);
        }

        if (semester.HasValue)
        {
            students = students.Where(student => student.Semester == semester.Value);
        }

        return students;
    }

    private async Task LoadDepartmentsAsync(StudentFormViewModel model)
    {
        model.Departments = await DepartmentOptionsAsync();
    }

    private static Student ToStudent(StudentFormViewModel model)
    {
        return new Student
        {
            StudentId = model.StudentId,
            FullName = model.FullName,
            Email = model.Email,
            Phone = model.Phone,
            Gender = model.Gender,
            DateOfBirth = model.DateOfBirth,
            Address = model.Address,
            Semester = model.Semester,
            AdmissionDate = model.AdmissionDate,
            DepartmentId = model.DepartmentId
        };
    }

    private static StudentFormViewModel FromStudent(Student student)
    {
        return new StudentFormViewModel
        {
            Id = student.Id,
            StudentId = student.StudentId,
            FullName = student.FullName,
            Email = student.Email,
            Phone = student.Phone,
            Gender = student.Gender,
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            Semester = student.Semester,
            AdmissionDate = student.AdmissionDate,
            DepartmentId = student.DepartmentId
        };
    }

    private static StudentProfileViewModel ToProfile(Student student)
    {
        return new StudentProfileViewModel
        {
            StudentId = student.StudentId,
            FullName = student.FullName,
            Email = student.Email,
            DepartmentName = student.Department.Name,
            Semester = student.Semester,
            Phone = student.Phone,
            Address = student.Address
        };
    }
}
