using ElkortihYassine_MVC.Entities;

namespace ElkortihYassine_MVC.Models.Courses;

public sealed class CourseCatalogViewModel
{
    public IReadOnlyList<CourseListItemViewModel> Courses { get; init; } = [];
    public IReadOnlyList<Category> Categories { get; init; } = [];
    public IReadOnlyList<string> Levels { get; init; } = [];
    public IReadOnlyList<string> Languages { get; init; } = [];
    public CourseCatalogQuery Query { get; init; } = new();
    public int TotalItems { get; init; }
    public int TotalPages { get; init; }
}
