namespace ElkortihYassine_MVC.Models.Courses;

public sealed class CourseListItemViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? ImageUrl { get; init; }
    public string Level { get; init; } = string.Empty;
    public string Language { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public DateTime CreatedAt { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string? InstructorName { get; init; }
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
}
