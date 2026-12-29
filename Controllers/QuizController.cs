using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Quizzes;
using ElkortihYassine_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

public class QuizController(ApplicationDbContext dbContext, IQuizService quizService) : Controller
{
    [Authorize(Roles = UserRoles.Instructor)]
    [HttpGet("Instructor/Chapters/{chapterId:int}/Quiz")]
    public async Task<IActionResult> Create(int chapterId, CancellationToken cancellationToken)
    {
        var chapter = await GetOwnedChapterAsync(chapterId, cancellationToken);
        if (chapter is null || chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        var existingQuizId = await dbContext.Quizzes
            .Where(quiz => quiz.ChapterId == chapterId)
            .Select(quiz => (int?)quiz.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (existingQuizId.HasValue)
        {
            return RedirectToAction(nameof(Manage), new { quizId = existingQuizId.Value });
        }

        return View("Create", new QuizEditorViewModel { ChapterId = chapter.Id, CourseId = chapter.CourseId, ChapterTitle = chapter.Title });
    }

    [Authorize(Roles = UserRoles.Instructor)]
    [HttpPost("Instructor/Chapters/{chapterId:int}/Quiz")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int chapterId, QuizEditorViewModel model, CancellationToken cancellationToken)
    {
        if (chapterId != model.ChapterId)
        {
            return BadRequest();
        }

        var chapter = await GetOwnedChapterAsync(chapterId, cancellationToken);
        if (chapter is null || chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        model.ChapterTitle = chapter.Title;
        model.CourseId = chapter.CourseId;
        var questions = ValidateAndNormalizeQuestions(model);
        if (!ModelState.IsValid)
        {
            return View("Create", model);
        }

        if (await dbContext.Quizzes.AnyAsync(quiz => quiz.ChapterId == chapterId, cancellationToken))
        {
            TempData["ErrorMessage"] = "Un quiz existe déjà pour ce chapitre.";
            return RedirectToAction(nameof(Index), "InstructorCurriculum", new { courseId = chapter.CourseId });
        }

        var quiz = new Quiz
        {
            ChapterId = chapterId,
            Title = model.Title.Trim(),
            PassScore = model.PassScore,
            Questions = questions
        };
        dbContext.Quizzes.Add(quiz);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "Le quiz du chapitre a été créé.";
        return RedirectToAction(nameof(Manage), new { quizId = quiz.Id });
    }

    [Authorize(Roles = UserRoles.Instructor)]
    [HttpGet("Instructor/Quizzes/{quizId:int}")]
    public async Task<IActionResult> Manage(int quizId, CancellationToken cancellationToken)
    {
        var quiz = await dbContext.Quizzes
            .AsNoTracking()
            .Include(item => item.Chapter)
            .Include(item => item.Questions.OrderBy(question => question.Id))
                .ThenInclude(question => question.Answers.OrderBy(answer => answer.Id))
            .FirstOrDefaultAsync(item => item.Id == quizId && item.Chapter.Course.InstructorId == CurrentUserId, cancellationToken);
        return quiz is null ? NotFound() : View("Manage", quiz);
    }

    [Authorize(Roles = UserRoles.Student)]
    [HttpGet("Quizzes/{quizId:int}")]
    public async Task<IActionResult> Take(int quizId, CancellationToken cancellationToken)
    {
        var studentId = CurrentUserId;
        var quiz = await dbContext.Quizzes
            .AsNoTracking()
            .Where(item => item.Id == quizId)
            .Select(item => new
            {
                item.Id,
                item.Title,
                item.PassScore,
                ChapterTitle = item.Chapter.Title,
                CourseId = item.Chapter.CourseId,
                Questions = item.Questions.OrderBy(question => question.Id).Select(question => new QuizQuestionTakeViewModel
                {
                    Id = question.Id,
                    Text = question.Text,
                    Points = question.Points,
                    AllowMultipleAnswers = question.AllowMultipleAnswers,
                    Answers = question.Answers.OrderBy(answer => answer.Id).Select(answer => new QuizAnswerTakeViewModel
                    {
                        Id = answer.Id,
                        Text = answer.Text
                    }).ToList()
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (quiz is null)
        {
            return NotFound();
        }

        if (!await dbContext.Enrollments.AnyAsync(enrollment => enrollment.StudentId == studentId && enrollment.CourseId == quiz.CourseId, cancellationToken))
        {
            return Forbid();
        }

        var history = await dbContext.QuizAttempts
            .AsNoTracking()
            .Where(attempt => attempt.StudentId == studentId && attempt.QuizId == quizId)
            .OrderByDescending(attempt => attempt.AttemptedAt)
            .Select(attempt => new QuizAttemptHistoryViewModel
            {
                Id = attempt.Id,
                Score = attempt.Score,
                IsPassed = attempt.IsPassed,
                AttemptedAt = attempt.AttemptedAt
            })
            .ToListAsync(cancellationToken);

        return View(new QuizTakeViewModel
        {
            QuizId = quiz.Id,
            Title = quiz.Title,
            ChapterTitle = quiz.ChapterTitle,
            PassScore = quiz.PassScore,
            Questions = quiz.Questions,
            Attempts = history
        });
    }

    [Authorize(Roles = UserRoles.Student)]
    [HttpPost("Quizzes/{quizId:int}/Submit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int quizId, QuizSubmissionViewModel model, CancellationToken cancellationToken)
    {
        var studentId = CurrentUserId;
        var courseId = await dbContext.Quizzes
            .Where(quiz => quiz.Id == quizId)
            .Select(quiz => (int?)quiz.Chapter.CourseId)
            .FirstOrDefaultAsync(cancellationToken);
        if (!courseId.HasValue)
        {
            return NotFound();
        }

        if (!await dbContext.Enrollments.AnyAsync(enrollment => enrollment.StudentId == studentId && enrollment.CourseId == courseId.Value, cancellationToken))
        {
            return Forbid();
        }

        try
        {
            var attempt = await quizService.SubmitAsync(quizId, studentId!, model.Questions, cancellationToken);
            return attempt is null ? NotFound() : RedirectToAction(nameof(Result), new { attemptId = attempt.Id });
        }
        catch (ArgumentException)
        {
            return BadRequest("Les réponses envoyées ne correspondent pas au quiz.");
        }
    }

    [Authorize(Roles = UserRoles.Student)]
    [HttpGet("QuizAttempts/{attemptId:int}")]
    public async Task<IActionResult> Result(int attemptId, CancellationToken cancellationToken)
    {
        var attempt = await dbContext.QuizAttempts
            .AsNoTracking()
            .Include(item => item.Quiz)
                .ThenInclude(quiz => quiz.Chapter)
            .Include(item => item.Quiz)
                .ThenInclude(quiz => quiz.Questions.OrderBy(question => question.Id))
                    .ThenInclude(question => question.Answers.OrderBy(answer => answer.Id))
            .Include(item => item.Answers)
            .FirstOrDefaultAsync(item => item.Id == attemptId && item.StudentId == CurrentUserId, cancellationToken);
        if (attempt is null)
        {
            return NotFound();
        }

        var selectedIds = attempt.Answers.Select(answer => answer.AnswerId).ToHashSet();
        return View(new QuizResultViewModel
        {
            AttemptId = attempt.Id,
            QuizId = attempt.QuizId,
            CourseId = attempt.Quiz.Chapter.CourseId,
            QuizTitle = attempt.Quiz.Title,
            ChapterTitle = attempt.Quiz.Chapter.Title,
            Score = attempt.Score,
            PassScore = attempt.Quiz.PassScore,
            IsPassed = attempt.IsPassed,
            AttemptedAt = attempt.AttemptedAt,
            Questions = attempt.Quiz.Questions.Select(question => new QuizQuestionResultViewModel
            {
                Text = question.Text,
                Points = question.Points,
                Answers = question.Answers.Select(answer => new QuizAnswerResultViewModel
                {
                    Text = answer.Text,
                    IsCorrect = answer.IsCorrect,
                    WasSelected = selectedIds.Contains(answer.Id)
                }).ToList()
            }).ToList()
        });
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private Task<Chapter?> GetOwnedChapterAsync(int chapterId, CancellationToken cancellationToken) =>
        dbContext.Chapters
            .Include(chapter => chapter.Course)
            .FirstOrDefaultAsync(chapter => chapter.Id == chapterId && chapter.Course.InstructorId == CurrentUserId, cancellationToken);

    private List<Question> ValidateAndNormalizeQuestions(QuizEditorViewModel model)
    {
        var questions = new List<Question>();
        foreach (var (question, index) in model.Questions.Select((item, index) => (item, index)))
        {
            if (string.IsNullOrWhiteSpace(question.Text))
            {
                continue;
            }

            var questionText = question.Text.Trim();
            var answers = question.Answers.Where(answer => !string.IsNullOrWhiteSpace(answer.Text)).ToList();
            if (questionText.Length > 2000)
            {
                ModelState.AddModelError($"Questions[{index}].Text", "La question ne peut pas dépasser 2 000 caractères.");
            }

            if (question.Points is < 1 or > 10000)
            {
                ModelState.AddModelError($"Questions[{index}].Points", "Attribuez de 1 à 10 000 points.");
            }

            if (answers.Count < 2 || answers.Any(answer => answer.Text.Trim().Length > 1000))
            {
                ModelState.AddModelError($"Questions[{index}].Answers", "Chaque question doit avoir au moins deux réponses de 1 000 caractères maximum.");
            }

            var correctCount = answers.Count(answer => answer.IsCorrect);
            if (correctCount == 0 || (question.AllowMultipleAnswers ? correctCount < 2 : correctCount != 1))
            {
                ModelState.AddModelError($"Questions[{index}].Answers", question.AllowMultipleAnswers
                    ? "Indiquez au moins deux bonnes réponses pour une question à choix multiple."
                    : "Indiquez exactement une bonne réponse pour une question à choix unique.");
            }

            questions.Add(new Question
            {
                Text = questionText,
                Points = question.Points,
                AllowMultipleAnswers = question.AllowMultipleAnswers,
                Answers = answers.Select(answer => new Answer
                {
                    Text = answer.Text.Trim(),
                    IsCorrect = answer.IsCorrect
                }).ToList()
            });
        }

        if (questions.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Questions), "Ajoutez au moins une question au quiz.");
        }

        return questions;
    }
}
