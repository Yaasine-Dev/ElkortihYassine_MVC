namespace ElkortihYassine_MVC.Models.Learning;

public sealed class EnrollmentConfirmationViewModel
{
    public int CourseId { get; init; }
    public string Title { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string? ImageUrl { get; init; }
}
