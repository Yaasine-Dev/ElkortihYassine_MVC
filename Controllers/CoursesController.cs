using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Services;
using ElkortihYassine_MVC.Models.Courses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

public class CoursesController(ICourseService courseService, ApplicationDbContext dbContext) : Controller
{
    public async Task<IActionResult> Index([FromQuery] CourseCatalogQuery query, CancellationToken cancellationToken)
    {
        var model = await courseService.SearchAsync(query, cancellationToken);
        return View(model);
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var model = await courseService.GetPublishedDetailsAsync(id, cancellationToken);
        if (model is null)
        {
            return NotFound();
        }

        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (studentId is not null)
        {
            model.IsEnrolled = await dbContext.Enrollments
                .AnyAsync(enrollment => enrollment.StudentId == studentId && enrollment.CourseId == id, cancellationToken);
            model.HasReviewed = model.IsEnrolled && await dbContext.Reviews
                .AnyAsync(review => review.StudentId == studentId && review.CourseId == id, cancellationToken);
        }

        return View(model);
    }
}
