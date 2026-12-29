namespace ElkortihYassine_MVC.Models.Dashboard;

public sealed class StudentDashboardViewModel
{
    public IReadOnlyList<StudentDashboardCourseViewModel> OngoingCourses { get; init; } = [];
    public IReadOnlyList<StudentDashboardCertificateViewModel> Certificates { get; init; } = [];
}

public sealed class StudentDashboardCourseViewModel
{
    public int CourseId { get; init; }
    public string Title { get; init; } = string.Empty;
    public decimal ProgressPercent { get; init; }
}

public sealed class StudentDashboardCertificateViewModel
{
    public int Id { get; init; }
    public string CertificateNumber { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public DateTime IssuedAt { get; init; }
}

public sealed class InstructorDashboardViewModel
{
    public decimal SimulatedRevenue { get; init; }
    public int TotalEnrollments { get; init; }
    public IReadOnlyList<InstructorCourseDashboardViewModel> Courses { get; init; } = [];
}

public sealed class InstructorCourseDashboardViewModel
{
    public int CourseId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int EnrollmentCount { get; init; }
    public decimal SimulatedRevenue { get; init; }
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
}

public sealed class AdminDashboardViewModel
{
    public int UserCount { get; init; }
    public int CourseCount { get; init; }
    public int EnrollmentCount { get; init; }
    public IReadOnlyList<string> MonthLabels { get; init; } = [];
    public IReadOnlyList<int> MonthlyEnrollments { get; init; } = [];
}
