using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Enrollment
{
    public int Id { get; set; }

    public string StudentId { get; set; } = string.Empty;

    public int CourseId { get; set; }

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

    [Range(0, 100)]
    public decimal ProgressPercent { get; set; }

    public int? LastLessonId { get; set; }

    public ApplicationUser Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ICollection<LessonProgress> LessonProgresses { get; set; } = new List<LessonProgress>();
}
