namespace ElkortihYassine_MVC.Models.Admin;

public sealed class AdminReviewViewModel
{
    public int Id { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public int Rating { get; init; }
    public string? Comment { get; init; }
    public DateTime CreatedAt { get; init; }
}
