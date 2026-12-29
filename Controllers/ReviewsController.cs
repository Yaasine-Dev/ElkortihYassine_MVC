using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize(Roles = UserRoles.Student)]
public class ReviewsController(ApplicationDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(int courseId, CancellationToken cancellationToken)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (studentId is null || !await IsEnrolledAsync(studentId, courseId, cancellationToken))
        {
            return Forbid();
        }

        if (await dbContext.Reviews.AnyAsync(review => review.StudentId == studentId && review.CourseId == courseId, cancellationToken))
        {
            TempData["StatusMessage"] = "Vous avez déjà laissé un avis pour cette formation.";
            return RedirectToAction("Details", "Courses", new { id = courseId });
        }

        var courseTitle = await dbContext.Courses
            .Where(course => course.Id == courseId)
            .Select(course => course.Title)
            .FirstOrDefaultAsync(cancellationToken);
        return courseTitle is null
            ? NotFound()
            : View(new ReviewFormViewModel { CourseId = courseId, CourseTitle = courseTitle });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewFormViewModel model, CancellationToken cancellationToken)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (studentId is null || !await IsEnrolledAsync(studentId, model.CourseId, cancellationToken))
        {
            return Forbid();
        }

        var courseTitle = await dbContext.Courses
            .Where(course => course.Id == model.CourseId)
            .Select(course => course.Title)
            .FirstOrDefaultAsync(cancellationToken);
        if (courseTitle is null)
        {
            return NotFound();
        }

        model.CourseTitle = courseTitle;
        if (await dbContext.Reviews.AnyAsync(review => review.StudentId == studentId && review.CourseId == model.CourseId, cancellationToken))
        {
            TempData["StatusMessage"] = "Vous avez déjà laissé un avis pour cette formation.";
            return RedirectToAction("Details", "Courses", new { id = model.CourseId });
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        dbContext.Reviews.Add(new Review
        {
            StudentId = studentId,
            CourseId = model.CourseId,
            Rating = model.Rating,
            Comment = model.Comment?.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (!await dbContext.Reviews.AnyAsync(review => review.StudentId == studentId && review.CourseId == model.CourseId, cancellationToken))
            {
                throw;
            }

            TempData["StatusMessage"] = "Vous avez déjà laissé un avis pour cette formation.";
            return RedirectToAction("Details", "Courses", new { id = model.CourseId });
        }

        TempData["StatusMessage"] = "Votre avis a été publié. Merci pour votre retour !";
        return RedirectToAction("Details", "Courses", new { id = model.CourseId });
    }

    private Task<bool> IsEnrolledAsync(string studentId, int courseId, CancellationToken cancellationToken) =>
        dbContext.Enrollments.AnyAsync(enrollment => enrollment.StudentId == studentId && enrollment.CourseId == courseId, cancellationToken);
}
