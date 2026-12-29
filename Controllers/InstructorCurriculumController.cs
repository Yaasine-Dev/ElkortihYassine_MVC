using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Learning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize(Roles = UserRoles.Instructor)]
[Route("Instructor/Courses/{courseId:int}/Curriculum")]
public class InstructorCurriculumController(ApplicationDbContext dbContext, IWebHostEnvironment environment) : Controller
{
    private const long MaxPdfSize = 10 * 1024 * 1024;

    [HttpGet("")]
    public async Task<IActionResult> Index(int courseId, CancellationToken cancellationToken)
    {
        var course = await GetOwnedCourseAsync(courseId, cancellationToken);
        if (course is null || course.IsDeleted)
        {
            return NotFound();
        }

        var chapters = await dbContext.Chapters
            .AsNoTracking()
            .Where(chapter => chapter.CourseId == courseId)
            .OrderBy(chapter => chapter.Order)
            .Select(chapter => new CurriculumChapterViewModel
            {
                Id = chapter.Id,
                Title = chapter.Title,
                Order = chapter.Order,
                Lessons = chapter.Lessons.OrderBy(lesson => lesson.Order).Select(lesson => new CurriculumLessonViewModel
                {
                    Id = lesson.Id,
                    Title = lesson.Title,
                    Type = lesson.Type,
                    Order = lesson.Order,
                    Duration = lesson.Duration
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        return View(new CurriculumViewModel { CourseId = course.Id, CourseTitle = course.Title, Chapters = chapters });
    }

    [HttpGet("Chapters/Create")]
    public async Task<IActionResult> CreateChapter(int courseId, CancellationToken cancellationToken)
    {
        if (await GetOwnedCourseAsync(courseId, cancellationToken) is not { IsDeleted: false })
        {
            return NotFound();
        }

        return View("ChapterForm", new ChapterFormViewModel { CourseId = courseId });
    }

    [HttpPost("Chapters/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateChapter(int courseId, ChapterFormViewModel model, CancellationToken cancellationToken)
    {
        if (courseId != model.CourseId || await GetOwnedCourseAsync(courseId, cancellationToken) is not { IsDeleted: false } course)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View("ChapterForm", model);
        }

        dbContext.Chapters.Add(new Chapter { CourseId = course.Id, Title = model.Title.Trim(), Order = model.Order });
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "Le chapitre a été créé.";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    [HttpGet("Chapters/{chapterId:int}/Edit")]
    public async Task<IActionResult> EditChapter(int courseId, int chapterId, CancellationToken cancellationToken)
    {
        var chapter = await GetOwnedChapterAsync(courseId, chapterId, cancellationToken);
        if (chapter is null || chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        return View("ChapterForm", new ChapterFormViewModel
        {
            Id = chapter.Id,
            CourseId = chapter.CourseId,
            Title = chapter.Title,
            Order = chapter.Order
        });
    }

    [HttpPost("Chapters/{chapterId:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditChapter(int courseId, int chapterId, ChapterFormViewModel model, CancellationToken cancellationToken)
    {
        if (chapterId != model.Id || courseId != model.CourseId)
        {
            return BadRequest();
        }

        var chapter = await GetOwnedChapterAsync(courseId, chapterId, cancellationToken);
        if (chapter is null || chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View("ChapterForm", model);
        }

        chapter.Title = model.Title.Trim();
        chapter.Order = model.Order;
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "Le chapitre a été modifié.";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    [HttpPost("Chapters/{chapterId:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteChapter(int courseId, int chapterId, CancellationToken cancellationToken)
    {
        var chapter = await GetOwnedChapterAsync(courseId, chapterId, cancellationToken);
        if (chapter is null || chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        var lessonIds = await dbContext.Lessons
            .Where(lesson => lesson.ChapterId == chapterId)
            .Select(lesson => lesson.Id)
            .ToListAsync(cancellationToken);
        if (await dbContext.Enrollments.AnyAsync(enrollment => enrollment.CourseId == courseId, cancellationToken) ||
            await dbContext.LessonProgresses.AnyAsync(progress => lessonIds.Contains(progress.LessonId), cancellationToken))
        {
            TempData["ErrorMessage"] = "Ce chapitre appartient à une formation avec des inscriptions; sa suppression pourrait perturber le programme suivi.";
            return RedirectToAction(nameof(Index), new { courseId });
        }

        dbContext.Chapters.Remove(chapter);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "Le chapitre et ses leçons ont été supprimés.";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    [HttpGet("Chapters/{chapterId:int}/Lessons/Create")]
    public async Task<IActionResult> CreateLesson(int courseId, int chapterId, CancellationToken cancellationToken)
    {
        var chapter = await GetOwnedChapterAsync(courseId, chapterId, cancellationToken);
        if (chapter is null || chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        var model = new LessonFormViewModel { ChapterId = chapterId };
        await PopulateChaptersAsync(model, courseId, cancellationToken);
        return View("LessonForm", model);
    }

    [HttpPost("Chapters/{chapterId:int}/Lessons/Create")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxPdfSize + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxPdfSize + 65536)]
    public async Task<IActionResult> CreateLesson(int courseId, int chapterId, LessonFormViewModel model, CancellationToken cancellationToken)
    {
        var chapter = await GetOwnedChapterAsync(courseId, chapterId, cancellationToken);
        if (chapter is null || chapter.Course.IsDeleted || chapterId != model.ChapterId)
        {
            return NotFound();
        }

        await ValidateLessonAsync(model, isEditing: false);
        if (!ModelState.IsValid)
        {
            await PopulateChaptersAsync(model, courseId, cancellationToken);
            return View("LessonForm", model);
        }

        var lesson = new Lesson
        {
            ChapterId = chapterId,
            Title = model.Title.Trim(),
            Type = model.Type,
            Duration = model.Duration,
            Order = model.Order,
            Content = model.Type == "Text" ? model.Content?.Trim() : null,
            ContentUrl = model.Type == "VideoUrl" ? model.ContentUrl!.Trim() : null
        };

        if (model.Type == "Pdf")
        {
            lesson.ContentUrl = await SavePdfAsync(model.PdfFile!, cancellationToken);
        }

        dbContext.Lessons.Add(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "La leçon a été créée.";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    [HttpGet("Chapters/{chapterId:int}/Lessons/{lessonId:int}/Edit")]
    public async Task<IActionResult> EditLesson(int courseId, int chapterId, int lessonId, CancellationToken cancellationToken)
    {
        var lesson = await GetOwnedLessonAsync(courseId, chapterId, lessonId, cancellationToken);
        if (lesson is null || lesson.Chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        var model = new LessonFormViewModel
        {
            Id = lesson.Id,
            ChapterId = chapterId,
            Title = lesson.Title,
            Type = lesson.Type,
            ContentUrl = lesson.Type == "VideoUrl" ? lesson.ContentUrl : null,
            Content = lesson.Type == "Text" ? lesson.Content : null,
            Duration = lesson.Duration,
            Order = lesson.Order,
            ExistingPdfFileName = lesson.Type == "Pdf" ? lesson.ContentUrl : null
        };
        await PopulateChaptersAsync(model, courseId, cancellationToken);
        return View("LessonForm", model);
    }

    [HttpPost("Chapters/{chapterId:int}/Lessons/{lessonId:int}/Edit")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxPdfSize + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxPdfSize + 65536)]
    public async Task<IActionResult> EditLesson(int courseId, int chapterId, int lessonId, LessonFormViewModel model, CancellationToken cancellationToken)
    {
        if (lessonId != model.Id || chapterId != model.ChapterId)
        {
            return BadRequest();
        }

        var lesson = await GetOwnedLessonAsync(courseId, chapterId, lessonId, cancellationToken);
        if (lesson is null || lesson.Chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        await ValidateLessonAsync(model, isEditing: true);
        if (!ModelState.IsValid)
        {
            model.ExistingPdfFileName = lesson.Type == "Pdf" ? lesson.ContentUrl : null;
            await PopulateChaptersAsync(model, courseId, cancellationToken);
            return View("LessonForm", model);
        }

        var oldPdfFile = lesson.Type == "Pdf" ? lesson.ContentUrl : null;
        lesson.Title = model.Title.Trim();
        lesson.Type = model.Type;
        lesson.Duration = model.Duration;
        lesson.Order = model.Order;
        lesson.Content = model.Type == "Text" ? model.Content?.Trim() : null;
        lesson.ContentUrl = model.Type switch
        {
            "VideoUrl" => model.ContentUrl!.Trim(),
            "Pdf" when model.PdfFile is not null => await SavePdfAsync(model.PdfFile, cancellationToken),
            "Pdf" => oldPdfFile,
            _ => null
        };

        await dbContext.SaveChangesAsync(cancellationToken);
        if (oldPdfFile is not null && (model.Type != "Pdf" || model.PdfFile is not null))
        {
            DeletePdf(oldPdfFile);
        }

        TempData["StatusMessage"] = "La leçon a été modifiée.";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    [HttpPost("Chapters/{chapterId:int}/Lessons/{lessonId:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLesson(int courseId, int chapterId, int lessonId, CancellationToken cancellationToken)
    {
        var lesson = await GetOwnedLessonAsync(courseId, chapterId, lessonId, cancellationToken);
        if (lesson is null || lesson.Chapter.Course.IsDeleted)
        {
            return NotFound();
        }

        if (await dbContext.Enrollments.AnyAsync(enrollment => enrollment.CourseId == courseId, cancellationToken) ||
            await dbContext.LessonProgresses.AnyAsync(progress => progress.LessonId == lessonId, cancellationToken))
        {
            TempData["ErrorMessage"] = "Cette leçon appartient à une formation avec des inscriptions et ne peut pas être supprimée afin de préserver le programme et la progression.";
            return RedirectToAction(nameof(Index), new { courseId });
        }

        var pdfFile = lesson.Type == "Pdf" ? lesson.ContentUrl : null;
        dbContext.Lessons.Remove(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (pdfFile is not null)
        {
            DeletePdf(pdfFile);
        }

        TempData["StatusMessage"] = "La leçon a été supprimée.";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private Task<Course?> GetOwnedCourseAsync(int courseId, CancellationToken cancellationToken) =>
        dbContext.Courses.FirstOrDefaultAsync(course => course.Id == courseId && course.InstructorId == CurrentUserId, cancellationToken);

    private Task<Chapter?> GetOwnedChapterAsync(int courseId, int chapterId, CancellationToken cancellationToken) =>
        dbContext.Chapters
            .Include(chapter => chapter.Course)
            .FirstOrDefaultAsync(chapter => chapter.Id == chapterId && chapter.CourseId == courseId && chapter.Course.InstructorId == CurrentUserId, cancellationToken);

    private Task<Lesson?> GetOwnedLessonAsync(int courseId, int chapterId, int lessonId, CancellationToken cancellationToken) =>
        dbContext.Lessons
            .Include(lesson => lesson.Chapter)
                .ThenInclude(chapter => chapter.Course)
            .FirstOrDefaultAsync(lesson => lesson.Id == lessonId && lesson.ChapterId == chapterId &&
                lesson.Chapter.CourseId == courseId && lesson.Chapter.Course.InstructorId == CurrentUserId, cancellationToken);

    private async Task PopulateChaptersAsync(LessonFormViewModel model, int courseId, CancellationToken cancellationToken)
    {
        model.Chapters = await dbContext.Chapters
            .AsNoTracking()
            .Where(chapter => chapter.CourseId == courseId && chapter.Course.InstructorId == CurrentUserId)
            .OrderBy(chapter => chapter.Order)
            .Select(chapter => new SelectListItem($"{chapter.Order}. {chapter.Title}", chapter.Id.ToString(), chapter.Id == model.ChapterId))
            .ToListAsync(cancellationToken);
    }

    private async Task ValidateLessonAsync(LessonFormViewModel model, bool isEditing)
    {
        if (model.Type == "VideoUrl")
        {
            if (!Uri.TryCreate(model.ContentUrl, UriKind.Absolute, out var videoUri) ||
                (videoUri.Scheme != Uri.UriSchemeHttps && videoUri.Scheme != Uri.UriSchemeHttp))
            {
                ModelState.AddModelError(nameof(model.ContentUrl), "Saisissez une URL vidéo HTTP ou HTTPS valide.");
            }
        }
        else if (model.Type == "Text")
        {
            if (string.IsNullOrWhiteSpace(model.Content))
            {
                ModelState.AddModelError(nameof(model.Content), "Le contenu de la leçon est obligatoire.");
            }

            ModelState.Remove(nameof(model.ContentUrl));
        }
        else if (model.Type == "Pdf")
        {
            ModelState.Remove(nameof(model.ContentUrl));
            if (model.PdfFile is not null && !await IsValidPdf(model.PdfFile))
            {
                ModelState.AddModelError(nameof(model.PdfFile), "Le fichier doit être un PDF valide de 10 Mo maximum.");
            }
            else if (!isEditing && model.PdfFile is null)
            {
                ModelState.AddModelError(nameof(model.PdfFile), "Sélectionnez un fichier PDF.");
            }
        }
    }

    private static async Task<bool> IsValidPdf(IFormFile file)
    {
        if (file.Length is <= 0 or > MaxPdfSize ||
            !string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var header = new byte[5];
        await using var stream = file.OpenReadStream();
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var read = await stream.ReadAsync(header.AsMemory(bytesRead));
            if (read == 0)
            {
                break;
            }

            bytesRead += read;
        }

        return bytesRead == header.Length && header.AsSpan().SequenceEqual("%PDF-"u8);
    }

    private async Task<string> SavePdfAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var fileName = $"{Guid.NewGuid():N}.pdf";
        var directory = GetPdfDirectory();
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, cancellationToken);
        return fileName;
    }

    private string GetPdfDirectory() => Path.Combine(environment.ContentRootPath, "App_Data", "lesson-pdfs");

    private void DeletePdf(string fileName)
    {
        if (Path.GetFileName(fileName) != fileName)
        {
            return;
        }

        var path = Path.Combine(GetPdfDirectory(), fileName);
        if (System.IO.File.Exists(path))
        {
            System.IO.File.Delete(path);
        }
    }
}
