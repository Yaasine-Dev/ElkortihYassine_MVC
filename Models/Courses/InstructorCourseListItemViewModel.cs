namespace ElkortihYassine_MVC.Models.Courses;

public sealed class InstructorCourseListItemViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsPublished { get; init; }
    public bool IsDeleted { get; init; }
    public bool HasEnrollments { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}
