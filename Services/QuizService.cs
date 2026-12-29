using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models.Quizzes;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Services;

public sealed class QuizService(ApplicationDbContext dbContext) : IQuizService
{
    public async Task<QuizAttempt?> SubmitAsync(
        int quizId,
        string studentId,
        IReadOnlyCollection<QuizQuestionSubmissionViewModel> responses,
        CancellationToken cancellationToken = default)
    {
        var quiz = await dbContext.Quizzes
            .Include(item => item.Questions)
                .ThenInclude(question => question.Answers)
            .FirstOrDefaultAsync(item => item.Id == quizId, cancellationToken);
        if (quiz is null)
        {
            return null;
        }

        if (quiz.Questions.Count == 0 || quiz.Questions.Sum(question => question.Points) <= 0)
        {
            throw new InvalidOperationException("Ce quiz ne contient pas de questions notables.");
        }

        if (responses.GroupBy(response => response.QuestionId).Any(group => group.Count() > 1))
        {
            throw new ArgumentException("Une question a été envoyée plusieurs fois.", nameof(responses));
        }

        var questionsById = quiz.Questions.ToDictionary(question => question.Id);
        var responseByQuestion = responses.ToDictionary(response => response.QuestionId);
        if (responseByQuestion.Keys.Any(questionId => !questionsById.ContainsKey(questionId)))
        {
            throw new ArgumentException("Le formulaire contient une question invalide.", nameof(responses));
        }

        var selectedAnswerIds = new HashSet<int>();
        var earnedPoints = 0;
        foreach (var question in quiz.Questions)
        {
            var selected = responseByQuestion.TryGetValue(question.Id, out var response)
                ? response.SelectedAnswerIds
                : [];
            if (selected.Count != selected.Distinct().Count())
            {
                throw new ArgumentException("Une réponse a été sélectionnée plusieurs fois.", nameof(responses));
            }

            var validAnswerIds = question.Answers.Select(answer => answer.Id).ToHashSet();
            if (selected.Any(answerId => !validAnswerIds.Contains(answerId)))
            {
                throw new ArgumentException("Une réponse ne correspond pas à cette question.", nameof(responses));
            }

            foreach (var answerId in selected)
            {
                selectedAnswerIds.Add(answerId);
            }

            var correctAnswerIds = question.Answers
                .Where(answer => answer.IsCorrect)
                .Select(answer => answer.Id)
                .ToHashSet();
            if (selected.ToHashSet().SetEquals(correctAnswerIds))
            {
                earnedPoints += question.Points;
            }
        }

        var totalPoints = quiz.Questions.Sum(question => question.Points);
        var score = Math.Round(earnedPoints * 100m / totalPoints, 2, MidpointRounding.AwayFromZero);
        var attempt = new QuizAttempt
        {
            StudentId = studentId,
            QuizId = quiz.Id,
            Score = score,
            IsPassed = score >= quiz.PassScore,
            AttemptedAt = DateTime.UtcNow,
            Answers = selectedAnswerIds.Select(answerId => new QuizAttemptAnswer { AnswerId = answerId }).ToList()
        };

        dbContext.QuizAttempts.Add(attempt);
        await dbContext.SaveChangesAsync(cancellationToken);
        return attempt;
    }
}
