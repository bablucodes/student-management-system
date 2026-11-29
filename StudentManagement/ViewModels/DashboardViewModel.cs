namespace StudentManagement.ViewModels;

public class DashboardViewModel
{
    public string RoleName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int FacultyCount { get; set; }
    public int CourseCount { get; set; }
    public decimal AttendanceRate { get; set; }
    public int EnrolledCourseCount { get; set; }
    public decimal? AverageMark { get; set; }
    public int CurrentSemester { get; set; }
    public List<RecentStudentViewModel> RecentStudents { get; set; } = [];
}

public class RecentStudentViewModel
{
    public int Id { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateOnly AdmissionDate { get; set; }
}
