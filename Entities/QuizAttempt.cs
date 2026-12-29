using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class QuizAttempt
{
    public int Id { get; set; }

    [Required]
    public string StudentId { get; set; } = string.Empty;

    public int QuizId { get; set; }

    [Range(0, 100)]
    public decimal Score { get; set; }

    public bool IsPassed { get; set; }

    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser Student { get; set; } = null!;
    public Quiz Quiz { get; set; } = null!;
    public ICollection<QuizAttemptAnswer> Answers { get; set; } = new List<QuizAttemptAnswer>();
}
