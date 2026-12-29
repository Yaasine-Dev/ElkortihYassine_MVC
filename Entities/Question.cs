using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Question
{
    public int Id { get; set; }

    [Required]
    [StringLength(2000)]
    public string Text { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Points { get; set; }

    public bool AllowMultipleAnswers { get; set; }

    public int QuizId { get; set;}

    public Quiz Quiz { get; set; } = null!;
    public ICollection<Answer> Answers { get; set; } = new List<Answer>();
}
