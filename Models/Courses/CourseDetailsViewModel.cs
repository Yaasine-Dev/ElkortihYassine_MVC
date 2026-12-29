using ElkortihYassine_MVC.Entities;

namespace ElkortihYassine_MVC.Models.Courses;

public sealed class CourseDetailsViewModel
{
    public Course Course { get; init; } = null!;
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
    public bool IsEnrolled { get; set; }
    public bool HasReviewed { get; set; }
}
