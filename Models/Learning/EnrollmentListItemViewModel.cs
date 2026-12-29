namespace ElkortihYassine_MVC.Models.Learning;

public sealed class EnrollmentListItemViewModel
{
    public int EnrollmentId { get; init; }
    public int CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public string? ImageUrl { get; init; }
    public string? InstructorName { get; init; }
    public decimal ProgressPercent { get; init; }
    public int? LastLessonId { get; init; }
}
