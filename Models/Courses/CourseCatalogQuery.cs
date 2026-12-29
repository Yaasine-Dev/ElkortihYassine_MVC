namespace ElkortihYassine_MVC.Models.Courses;

public sealed class CourseCatalogQuery
{
    public string? Keyword { get; set; }
    public int? CategoryId { get; set; }
    public string? Level { get; set; }
    public string? Language { get; set; }
    public string SortBy { get; set; } = "date";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}
