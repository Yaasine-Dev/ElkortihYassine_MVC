namespace ElkortihYassine_MVC.Models.Admin;

public sealed class AdminCourseViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string InstructorName { get; init; } = string.Empty;
    public bool IsPublished { get; init; }
    public bool IsDeleted { get; init; }
    public int EnrollmentCount { get; init; }
}
