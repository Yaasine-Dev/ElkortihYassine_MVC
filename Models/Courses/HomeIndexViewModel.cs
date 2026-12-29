namespace ElkortihYassine_MVC.Models.Courses;

public sealed class HomeIndexViewModel
{
    public IReadOnlyList<CourseListItemViewModel> FeaturedCourses { get; init; } = [];
    public int PublishedCourseCount { get; init; }
    public int CategoryCount { get; init; }
}
