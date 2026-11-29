using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Data;
using StudentManagement.Models;
using StudentManagement.ViewModels;

namespace StudentManagement.Controllers;

[Authorize(Roles = "Admin")]
public class FacultyController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new FacultyListViewModel
        {
            FacultyMembers = await dbContext.Faculties
                .AsNoTracking()
                .OrderBy(faculty => faculty.FullName)
                .Select(faculty => new FacultyListItemViewModel
                {
                    Id = faculty.Id,
                    EmployeeId = faculty.EmployeeId,
                    FullName = faculty.FullName,
                    Email = faculty.Email,
                    DepartmentName = faculty.Department.Name,
                    AssignedCourseCount = faculty.Courses.Count,
                    HasLoginAccount = faculty.ApplicationUserId != null
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new FacultyFormViewModel();
        await LoadDepartmentsAsync(model);
        return View(model);
    }

    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Create(FacultyFormViewModel model)
    {
        model.EmployeeId = model.EmployeeId?.Trim().ToUpperInvariant() ?? string.Empty;
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(model.InitialPassword))
        {
            ModelState.AddModelError(nameof(model.InitialPassword), "Set a temporary password for the faculty login.");
        }
        else if (model.InitialPassword.Length < 12)
        {
            ModelState.AddModelError(
                nameof(model.InitialPassword),
                "Initial password must be at least 12 characters.");
        }

        if (await dbContext.Faculties.AnyAsync(faculty => faculty.EmployeeId == model.EmployeeId))
        {
            ModelState.AddModelError(nameof(model.EmployeeId), "This employee ID is already in use.");
        }

        if (await dbContext.Faculties.AnyAsync(faculty => faculty.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "A faculty record already uses this email.");
        }

        if (await userManager.FindByEmailAsync(model.Email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "A login account already uses this email.");
        }

        await ValidateDepartmentAsync(model.DepartmentId);
        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = false,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(user, model.InitialPassword);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync();
            AddIdentityErrors(createResult);
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, "Faculty");
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            AddIdentityErrors(roleResult);
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        var faculty = new Faculty
        {
            EmployeeId = model.EmployeeId,
            FullName = model.FullName,
            Email = model.Email,
            Phone = model.Phone,
            DepartmentId = model.DepartmentId,
            ApplicationUserId = user.Id
        };
        dbContext.Faculties.Add(faculty);

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] = "Faculty profile and Faculty login account created.";
        TempData["InfoMessage"] = "Share the temporary password with the faculty member through a secure channel.";
        return RedirectToAction(nameof(Details), new { id = faculty.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var faculty = await dbContext.Faculties
            .AsNoTracking()
            .Include(item => item.Department)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (faculty is null)
        {
            return NotFound();
        }

        var model = new FacultyDetailsViewModel
        {
            Id = faculty.Id,
            EmployeeId = faculty.EmployeeId,
            FullName = faculty.FullName,
            Email = faculty.Email,
            Phone = faculty.Phone,
            DepartmentName = faculty.Department.Name,
            HasLoginAccount = faculty.ApplicationUserId is not null,
            Courses = await dbContext.Courses
                .AsNoTracking()
                .Where(course => course.FacultyId == id)
                .OrderBy(course => course.Code)
                .Select(course => new CourseListItemViewModel
                {
                    Id = course.Id,
                    Code = course.Code,
                    Name = course.Name,
                    Credits = course.Credits,
                    DepartmentName = course.Department.Name,
                    ActiveEnrollmentCount = course.Enrollments.Count(enrollment => enrollment.IsActive)
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var faculty = await dbContext.Faculties.FindAsync(id);
        if (faculty is null)
        {
            return NotFound();
        }

        var model = new FacultyFormViewModel
        {
            Id = faculty.Id,
            EmployeeId = faculty.EmployeeId,
            FullName = faculty.FullName,
            Email = faculty.Email,
            Phone = faculty.Phone,
            DepartmentId = faculty.DepartmentId
        };

        await LoadDepartmentsAsync(model);
        return View(model);
    }

    [ValidateAntiForgeryToken]
    [HttpPost]
    public async Task<IActionResult> Edit(int id, FacultyFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var faculty = await dbContext.Faculties.FindAsync(id);
        if (faculty is null)
        {
            return NotFound();
        }

        model.EmployeeId = model.EmployeeId?.Trim().ToUpperInvariant() ?? string.Empty;
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;

        if (await dbContext.Faculties.AnyAsync(item => item.Id != id && item.EmployeeId == model.EmployeeId))
        {
            ModelState.AddModelError(nameof(model.EmployeeId), "This employee ID is already in use.");
        }

        if (await dbContext.Faculties.AnyAsync(item => item.Id != id && item.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "A faculty record already uses this email.");
        }

        var linkedUser = faculty.ApplicationUserId is null
            ? null
            : await userManager.FindByIdAsync(faculty.ApplicationUserId);

        if (linkedUser is not null)
        {
            var otherUser = await userManager.FindByEmailAsync(model.Email);
            if (otherUser is not null && otherUser.Id != linkedUser.Id)
            {
                ModelState.AddModelError(nameof(model.Email), "A login account already uses this email.");
            }
        }

        if (faculty.DepartmentId != model.DepartmentId &&
            await dbContext.Courses.AnyAsync(course => course.FacultyId == id))
        {
            ModelState.AddModelError(nameof(model.DepartmentId),
                "Reassign this faculty member's courses before changing their department.");
        }

        await ValidateDepartmentAsync(model.DepartmentId);
        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        if (linkedUser is not null)
        {
            linkedUser.FullName = model.FullName;
            linkedUser.Email = model.Email;
            linkedUser.UserName = model.Email;
            linkedUser.NormalizedEmail = userManager.NormalizeEmail(model.Email);
            linkedUser.NormalizedUserName = userManager.NormalizeName(model.Email);

            var updateResult = await userManager.UpdateAsync(linkedUser);
            if (!updateResult.Succeeded)
            {
                AddIdentityErrors(updateResult);
                await LoadDepartmentsAsync(model);
                return View(model);
            }
        }

        faculty.EmployeeId = model.EmployeeId;
        faculty.FullName = model.FullName;
        faculty.Email = model.Email;
        faculty.Phone = model.Phone;
        faculty.DepartmentId = model.DepartmentId;
        await dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = "Faculty information updated successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var faculty = await dbContext.Faculties
            .AsNoTracking()
            .Include(item => item.Department)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (faculty is null)
        {
            return NotFound();
        }

        ViewData["HasCourses"] = await dbContext.Courses.AnyAsync(course => course.FacultyId == id);
        return View(faculty);
    }

    [ValidateAntiForgeryToken]
    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var faculty = await dbContext.Faculties.FindAsync(id);
        if (faculty is null)
        {
            return NotFound();
        }

        if (await dbContext.Courses.AnyAsync(course => course.FacultyId == id))
        {
            TempData["ErrorMessage"] = "Reassign this faculty member's courses before deleting the profile.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        if (faculty.ApplicationUserId is not null)
        {
            var user = await userManager.FindByIdAsync(faculty.ApplicationUserId);
            if (user is not null)
            {
                var result = await userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    TempData["ErrorMessage"] = "The linked login could not be removed; the faculty profile was kept.";
                    return RedirectToAction(nameof(Details), new { id });
                }
            }
        }

        dbContext.Faculties.Remove(faculty);
        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] = "Faculty profile and linked login deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateDepartmentAsync(int departmentId)
    {
        if (!await dbContext.Departments.AnyAsync(department => department.Id == departmentId))
        {
            ModelState.AddModelError(nameof(FacultyFormViewModel.DepartmentId), "Select a valid department.");
        }
    }

    private async Task LoadDepartmentsAsync(FacultyFormViewModel model)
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
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
