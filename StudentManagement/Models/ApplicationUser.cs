using Microsoft.AspNetCore.Identity;

namespace StudentManagement.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Student? Student { get; set; }
    public Faculty? Faculty { get; set; }
}
