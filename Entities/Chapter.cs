using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Chapter
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int Order { get; set; }

    public int CourseId { get; set; }

    public Course Course { get; set; } = null!;
    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
}
