using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Review
{
    public int Id { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(2000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string StudentId { get; set; } = string.Empty;

    public int CourseId { get; set; }

    public ApplicationUser Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
}
