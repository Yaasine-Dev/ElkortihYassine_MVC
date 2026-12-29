namespace ElkortihYassine_MVC.Models.Quizzes;

public sealed class QuizSubmissionViewModel
{
    public List<QuizQuestionSubmissionViewModel> Questions { get; set; } = [];
}

public sealed class QuizQuestionSubmissionViewModel
{
    public int QuestionId { get; set; }
    public List<int> SelectedAnswerIds { get; set; } = [];
}
