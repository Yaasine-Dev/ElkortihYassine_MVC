namespace ElkortihYassine_MVC.Models.Quizzes;

public sealed class QuizTakeViewModel
{
    public int QuizId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ChapterTitle { get; init; } = string.Empty;
    public decimal PassScore { get; init; }
    public IReadOnlyList<QuizQuestionTakeViewModel> Questions { get; init; } = [];
    public IReadOnlyList<QuizAttemptHistoryViewModel> Attempts { get; init; } = [];
}

public sealed class QuizQuestionTakeViewModel
{
    public int Id { get; init; }
    public string Text { get; init; } = string.Empty;
    public int Points { get; init; }
    public bool AllowMultipleAnswers { get; init; }
    public IReadOnlyList<QuizAnswerTakeViewModel> Answers { get; init; } = [];
}

public sealed class QuizAnswerTakeViewModel
{
    public int Id { get; init; }
    public string Text { get; init; } = string.Empty;
}

public sealed class QuizAttemptHistoryViewModel
{
    public int Id { get; init; }
    public decimal Score { get; init; }
    public bool IsPassed { get; init; }
    public DateTime AttemptedAt { get; init; }
}
