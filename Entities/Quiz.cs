using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Quiz
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Range(0, 100)]
    public decimal PassScore { get; set; }

    public int ChapterId { get; set; }

    public Chapter Chapter { get; set; } = null!;
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<QuizAttempt> Attempts { get; set; } = new List<QuizAttempt>();
}
