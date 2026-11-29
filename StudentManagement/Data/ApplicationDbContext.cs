using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Models;

namespace StudentManagement.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<Faculty> Faculties => Set<Faculty>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Attendance> AttendanceRecords => Set<Attendance>();
    public DbSet<Mark> Marks => Set<Mark>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Student>()
            .HasIndex(student => student.StudentId)
            .IsUnique();

        builder.Entity<Student>()
            .HasIndex(student => student.Email)
            .IsUnique();

        builder.Entity<Department>()
            .HasIndex(department => department.Code)
            .IsUnique();

        builder.Entity<Course>()
            .HasIndex(course => course.Code)
            .IsUnique();

        builder.Entity<Faculty>()
            .HasIndex(faculty => faculty.EmployeeId)
            .IsUnique();

        builder.Entity<Faculty>()
            .HasIndex(faculty => faculty.Email)
            .IsUnique();

        builder.Entity<Student>()
            .HasOne(student => student.ApplicationUser)
            .WithOne(user => user.Student)
            .HasForeignKey<Student>(student => student.ApplicationUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Faculty>()
            .HasOne(faculty => faculty.ApplicationUser)
            .WithOne(user => user.Faculty)
            .HasForeignKey<Faculty>(faculty => faculty.ApplicationUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Enrollment>()
            .HasKey(enrollment => new { enrollment.StudentId, enrollment.CourseId });

        builder.Entity<Enrollment>()
            .HasOne(enrollment => enrollment.Student)
            .WithMany(student => student.Enrollments)
            .HasForeignKey(enrollment => enrollment.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Enrollment>()
            .HasOne(enrollment => enrollment.Course)
            .WithMany(course => course.Enrollments)
            .HasForeignKey(enrollment => enrollment.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Attendance>()
            .HasKey(attendance => new
            {
                attendance.StudentId,
                attendance.CourseId,
                attendance.AttendanceDate
            });

        builder.Entity<Attendance>()
            .HasOne(attendance => attendance.Student)
            .WithMany(student => student.AttendanceRecords)
            .HasForeignKey(attendance => attendance.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Attendance>()
            .HasOne(attendance => attendance.Course)
            .WithMany(course => course.AttendanceRecords)
            .HasForeignKey(attendance => attendance.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Attendance>()
            .HasOne(attendance => attendance.Enrollment)
            .WithMany()
            .HasForeignKey(attendance => new
            {
                attendance.StudentId,
                attendance.CourseId
            })
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Mark>()
            .Property(mark => mark.InternalMarks)
            .HasPrecision(5, 2);

        builder.Entity<Mark>()
            .Property(mark => mark.ExaminationMarks)
            .HasPrecision(5, 2);

        builder.Entity<Mark>()
            .Property(mark => mark.MaximumMarks)
            .HasPrecision(5, 2);

        builder.Entity<Mark>()
            .HasIndex(mark => new { mark.StudentId, mark.CourseId })
            .IsUnique();

        builder.Entity<Mark>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_Marks_ValidScores",
                "[InternalMarks] >= 0 AND [ExaminationMarks] >= 0 AND [MaximumMarks] > 0 AND " +
                "[InternalMarks] <= [MaximumMarks] AND [ExaminationMarks] <= [MaximumMarks] AND " +
                "[InternalMarks] + [ExaminationMarks] <= [MaximumMarks] AND [MaximumMarks] <= 100"));

        builder.Entity<Mark>()
            .HasOne(mark => mark.Enrollment)
            .WithMany()
            .HasForeignKey(mark => new { mark.StudentId, mark.CourseId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Mark>()
            .HasOne(mark => mark.Student)
            .WithMany(student => student.Marks)
            .HasForeignKey(mark => mark.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Mark>()
            .HasOne(mark => mark.Course)
            .WithMany(course => course.Marks)
            .HasForeignKey(mark => mark.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
