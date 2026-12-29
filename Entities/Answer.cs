using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Answer
{
    public int Id { get; set; }

    [Required]
    [StringLength(1000)]
    public string Text { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    public int QuestionId { get; set; }

    public Question Question { get; set; } = null!;
    public ICollection<QuizAttemptAnswer> AttemptSelections { get; set; } = new List<QuizAttemptAnswer>();
}
