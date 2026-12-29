using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Models.Quizzes;

public sealed class QuizEditorViewModel
{
    public int ChapterId { get; set; }

    public int CourseId { get; set; }

    public string ChapterTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le titre du quiz est obligatoire.")]
    [StringLength(200)]
    [Display(Name = "Titre du quiz")]
    public string Title { get; set; } = string.Empty;

    [Range(0, 100, ErrorMessage = "Le score minimal doit être compris entre 0 et 100 %.")]
    [Display(Name = "Score minimal de réussite (%)")]
    public decimal PassScore { get; set; } = 60;

    public List<QuizQuestionEditorViewModel> Questions { get; set; } =
    [
        new QuizQuestionEditorViewModel
        {
            Points = 1,
            Answers = [new(), new()]
        }
    ];
}

public sealed class QuizQuestionEditorViewModel
{
    public string Text { get; set; } = string.Empty;

    public int Points { get; set; } = 1;

    public bool AllowMultipleAnswers { get; set; }

    public List<QuizAnswerEditorViewModel> Answers { get; set; } = [];
}

public sealed class QuizAnswerEditorViewModel
{
    public string Text { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}
