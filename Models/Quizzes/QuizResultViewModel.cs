namespace ElkortihYassine_MVC.Models.Quizzes;

public sealed class QuizResultViewModel
{
    public int AttemptId { get; init; }
    public int QuizId { get; init; }
    public int CourseId { get; init; }
    public string QuizTitle { get; init; } = string.Empty;
    public string ChapterTitle { get; init; } = string.Empty;
    public decimal Score { get; init; }
    public decimal PassScore { get; init; }
    public bool IsPassed { get; init; }
    public DateTime AttemptedAt { get; init; }
    public IReadOnlyList<QuizQuestionResultViewModel> Questions { get; init; } = [];
}

public sealed class QuizQuestionResultViewModel
{
    public string Text { get; init; } = string.Empty;
    public int Points { get; init; }
    public IReadOnlyList<QuizAnswerResultViewModel> Answers { get; init; } = [];
}

public sealed class QuizAnswerResultViewModel
{
    public string Text { get; init; } = string.Empty;
    public bool IsCorrect { get; init; }
    public bool WasSelected { get; init; }
}
