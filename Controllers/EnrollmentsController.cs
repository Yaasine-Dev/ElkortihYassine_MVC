using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Learning;
using ElkortihYassine_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize(Roles = UserRoles.Student)]
public class EnrollmentsController(ApplicationDbContext dbContext, IProgressService progressService, IWebHostEnvironment environment) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        var enrollments = await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == userId)
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .Select(enrollment => new EnrollmentListItemViewModel
            {
                EnrollmentId = enrollment.Id,
                CourseId = enrollment.CourseId,
                CourseTitle = enrollment.Course.Title,
                ImageUrl = enrollment.Course.ImageUrl,
                InstructorName = enrollment.Course.Instructor == null ? null : enrollment.Course.Instructor.FullName,
                ProgressPercent = enrollment.ProgressPercent,
                LastLessonId = enrollment.LastLessonId
            })
            .ToListAsync(cancellationToken);

        return View(enrollments);
    }

    public async Task<IActionResult> Confirm(int courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses
            .AsNoTracking()
            .Where(item => item.Id == courseId && item.IsPublished && !item.IsDeleted)
            .Select(item => new EnrollmentConfirmationViewModel
            {
                CourseId = item.Id,
                Title = item.Title,
                Price = item.Price,
                ImageUrl = item.ImageUrl
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (course is null)
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        if (await dbContext.Enrollments.AnyAsync(enrollment => enrollment.StudentId == userId && enrollment.CourseId == courseId, cancellationToken))
        {
            return RedirectToAction(nameof(Learn), new { courseId });
        }

        return View(course);
    }

    [HttpPost, ActionName("Confirm")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmEnrollment(int courseId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        var course = await dbContext.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == courseId && item.IsPublished && !item.IsDeleted, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        var existingEnrollment = await dbContext.Enrollments
            .AsNoTracking()
            .FirstOrDefaultAsync(enrollment => enrollment.StudentId == userId && enrollment.CourseId == courseId, cancellationToken);
        if (existingEnrollment is not null)
        {
            return RedirectToAction(nameof(Learn), new { courseId });
        }

        dbContext.Enrollments.Add(new Enrollment
        {
            StudentId = userId,
            CourseId = course.Id,
            EnrolledAt = DateTime.UtcNow,
            ProgressPercent = 0
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        TempData["StatusMessage"] = "Inscription confirmée. Le paiement est simulé : aucun montant n’a été débité.";
        return RedirectToAction(nameof(Learn), new { courseId });
    }

    public async Task<IActionResult> Learn(int courseId, int? lessonId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var enrollment = await dbContext.Enrollments
            .Include(item => item.Course)
            .FirstOrDefaultAsync(item => item.CourseId == courseId && item.StudentId == userId, cancellationToken);
        if (enrollment is null)
        {
            return NotFound();
        }

        var lessons = await dbContext.Lessons
            .AsNoTracking()
            .Include(lesson => lesson.Chapter)
            .Where(lesson => lesson.Chapter.CourseId == courseId)
            .OrderBy(lesson => lesson.Chapter.Order)
            .ThenBy(lesson => lesson.Order)
            .ToListAsync(cancellationToken);
        if (lessons.Count == 0)
        {
            TempData["ErrorMessage"] = "Le programme de cette formation ne contient pas encore de leçons.";
            return RedirectToAction(nameof(Index));
        }

        var selectedLesson = lessonId.HasValue
            ? lessons.FirstOrDefault(lesson => lesson.Id == lessonId.Value)
            : enrollment.LastLessonId.HasValue
                ? lessons.FirstOrDefault(lesson => lesson.Id == enrollment.LastLessonId.Value)
                : null;
        if (lessonId.HasValue && selectedLesson is null)
        {
            return NotFound();
        }

        selectedLesson ??= lessons[0];

        enrollment.LastLessonId = selectedLesson.Id;
        await dbContext.SaveChangesAsync(cancellationToken);

        var completedLessonIds = await dbContext.LessonProgresses
            .AsNoTracking()
            .Where(progress => progress.EnrollmentId == enrollment.Id && progress.IsCompleted)
            .Select(progress => progress.LessonId)
            .ToHashSetAsync(cancellationToken);
        var quizzes = await dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quiz.Chapter.CourseId == courseId)
            .OrderBy(quiz => quiz.Chapter.Order)
            .Select(quiz => new ReaderQuizViewModel
            {
                Id = quiz.Id,
                ChapterId = quiz.ChapterId,
                Title = quiz.Title,
                ChapterTitle = quiz.Chapter.Title
            })
            .ToListAsync(cancellationToken);
        var lessonIndex = lessons.FindIndex(lesson => lesson.Id == selectedLesson.Id);

        return View(new CourseReaderViewModel
        {
            Enrollment = enrollment,
            Lesson = selectedLesson,
            Lessons = lessons,
            Quizzes = quizzes,
            CompletedLessonIds = completedLessonIds,
            ProgressPercent = enrollment.ProgressPercent,
            PreviousLessonId = lessonIndex > 0 ? lessons[lessonIndex - 1].Id : null,
            NextLessonId = lessonIndex + 1 < lessons.Count ? lessons[lessonIndex + 1].Id : null
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkCompleted(MarkLessonCompletedViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { message = "Leçon invalide." });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var enrollment = await dbContext.Enrollments
            .FirstOrDefaultAsync(item => item.StudentId == userId &&
                item.CourseId == dbContext.Lessons.Where(lesson => lesson.Id == model.LessonId)
                    .Select(lesson => lesson.Chapter.CourseId).FirstOrDefault(), cancellationToken);
        if (enrollment is null)
        {
            return NotFound(new { message = "Inscription introuvable." });
        }

        var progress = await dbContext.LessonProgresses
            .FirstOrDefaultAsync(item => item.EnrollmentId == enrollment.Id && item.LessonId == model.LessonId, cancellationToken);
        if (progress is null)
        {
            progress = new LessonProgress
            {
                EnrollmentId = enrollment.Id,
                LessonId = model.LessonId,
                IsCompleted = true,
                CompletedAt = DateTime.UtcNow
            };
            dbContext.LessonProgresses.Add(progress);
        }
        else if (!progress.IsCompleted)
        {
            progress.IsCompleted = true;
            progress.CompletedAt = DateTime.UtcNow;
        }

        enrollment.LastLessonId = model.LessonId;
        await dbContext.SaveChangesAsync(cancellationToken);
        var percent = await progressService.RecalculateAsync(enrollment.Id, cancellationToken);
        return Json(new { success = true, progressPercent = percent, message = "Leçon terminée !" });
    }

    public async Task<IActionResult> DownloadPdf(int lessonId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var lesson = await dbContext.Lessons
            .AsNoTracking()
            .Where(item => item.Id == lessonId && item.Type == "Pdf")
            .Select(item => new
            {
                item.ContentUrl,
                CourseId = item.Chapter.CourseId
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (lesson is null || string.IsNullOrWhiteSpace(lesson.ContentUrl))
        {
            return NotFound();
        }

        if (!await dbContext.Enrollments.AnyAsync(enrollment =>
                enrollment.StudentId == userId && enrollment.CourseId == lesson.CourseId, cancellationToken))
        {
            return Forbid();
        }

        if (Path.GetFileName(lesson.ContentUrl) != lesson.ContentUrl)
        {
            return NotFound();
        }

        var path = Path.Combine(environment.ContentRootPath, "App_Data", "lesson-pdfs", lesson.ContentUrl);
        if (!System.IO.File.Exists(path))
        {
            return NotFound();
        }

        return PhysicalFile(path, "application/pdf");
    }
}
