using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Lesson
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Type { get; set; } = string.Empty;

    [Url]
    [StringLength(500)]
    public string? ContentUrl { get; set; }

    public string? Content { get; set; }

    [Range(0, int.MaxValue)]
    public int Duration { get; set; }

    [Range(0, int.MaxValue)]
    public int Order { get; set; }

    public int ChapterId { get; set; }

    public Chapter Chapter { get; set; } = null!;
    public ICollection<LessonProgress> Progresses { get; set; } = new List<LessonProgress>();
}
