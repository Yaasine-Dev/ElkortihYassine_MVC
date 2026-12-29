using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models.Quizzes;

namespace ElkortihYassine_MVC.Services;

public interface IQuizService
{
    Task<QuizAttempt?> SubmitAsync(
        int quizId,
        string studentId,
        IReadOnlyCollection<QuizQuestionSubmissionViewModel> responses,
        CancellationToken cancellationToken = default);
}
