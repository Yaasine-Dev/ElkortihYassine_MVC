using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Courses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize(Roles = UserRoles.Instructor)]
[Route("Instructor/Courses")]
public class InstructorCoursesController(ApplicationDbContext dbContext, IWebHostEnvironment environment) : Controller
{
    private const long MaxImageSize = 5 * 1024 * 1024;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        var courses = await dbContext.Courses
            .AsNoTracking()
            .Where(course => course.InstructorId == userId)
            .OrderByDescending(course => course.CreatedAt)
            .Select(course => new InstructorCourseListItemViewModel
            {
                Id = course.Id,
                Title = course.Title,
                IsPublished = course.IsPublished,
                IsDeleted = course.IsDeleted,
                HasEnrollments = course.Enrollments.Any(),
                CategoryName = course.Category.Name,
                CreatedAt = course.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return View("Index", courses);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new CourseFormViewModel();
        await PopulateCategoriesAsync(model, cancellationToken);
        return View("Form", model);
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxImageSize + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxImageSize + 65536)]
    public async Task<IActionResult> Create(CourseFormViewModel model, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        await ValidateFormAsync(model, cancellationToken);
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model, cancellationToken);
            return View("Form", model);
        }

        var course = new Course
        {
            Title = model.Title.Trim(),
            Description = model.Description?.Trim(),
            Level = model.Level.Trim(),
            Language = model.Language.Trim(),
            Price = model.Price,
            CategoryId = model.CategoryId,
            InstructorId = userId,
            CreatedAt = DateTime.UtcNow
        };

        if (model.Image is not null)
        {
            course.ImageUrl = await SaveImageAsync(model.Image, cancellationToken);
        }

        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "La formation a été créée.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:int}/Edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var course = await GetOwnedCourseAsync(id, userId, cancellationToken);
        if (course is null || course.IsDeleted)
        {
            return NotFound();
        }

        var model = new CourseFormViewModel
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            Level = course.Level,
            Language = course.Language,
            Price = course.Price,
            CategoryId = course.CategoryId,
            CurrentImageUrl = course.ImageUrl
        };
        await PopulateCategoriesAsync(model, cancellationToken);
        return View("Form", model);
    }

    [HttpPost("{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxImageSize + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxImageSize + 65536)]
    public async Task<IActionResult> Edit(int id, CourseFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var course = await GetOwnedCourseAsync(id, userId, cancellationToken);
        if (course is null || course.IsDeleted)
        {
            return NotFound();
        }

        await ValidateFormAsync(model, cancellationToken);
        if (!ModelState.IsValid)
        {
            model.CurrentImageUrl = course.ImageUrl;
            await PopulateCategoriesAsync(model, cancellationToken);
            return View("Form", model);
        }

        var oldImageUrl = course.ImageUrl;
        course.Title = model.Title.Trim();
        course.Description = model.Description?.Trim();
        course.Level = model.Level.Trim();
        course.Language = model.Language.Trim();
        course.Price = model.Price;
        course.CategoryId = model.CategoryId;
        if (model.Image is not null)
        {
            course.ImageUrl = await SaveImageAsync(model.Image, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        if (model.Image is not null && oldImageUrl is not null)
        {
            DeleteImage(oldImageUrl);
        }

        TempData["StatusMessage"] = "La formation a été modifiée.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/Publish")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id, bool publish, CancellationToken cancellationToken)
    {
        var course = await GetOwnedCourseAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier), cancellationToken);
        if (course is null || course.IsDeleted)
        {
            return NotFound();
        }

        course.IsPublished = publish;
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = publish ? "La formation est publiée." : "La formation est dépubliée.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:int}/Delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var course = await GetOwnedCourseAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier), cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        var model = new InstructorCourseListItemViewModel
        {
            Id = course.Id,
            Title = course.Title,
            IsPublished = course.IsPublished,
            IsDeleted = course.IsDeleted,
            HasEnrollments = await dbContext.Enrollments.AnyAsync(enrollment => enrollment.CourseId == id, cancellationToken),
            CategoryName = course.Category.Name,
            CreatedAt = course.CreatedAt
        };
        return View("Delete", model);
    }

    [HttpPost("{id:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var course = await GetOwnedCourseAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier), cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        if (course.IsDeleted)
        {
            return RedirectToAction(nameof(Index));
        }

        if (await dbContext.Enrollments.AnyAsync(enrollment => enrollment.CourseId == id, cancellationToken))
        {
            course.IsDeleted = true;
            course.IsPublished = false;
        }
        else
        {
            var imageUrl = course.ImageUrl;
            dbContext.Courses.Remove(course);
            await dbContext.SaveChangesAsync(cancellationToken);
            if (imageUrl is not null)
            {
                DeleteImage(imageUrl);
            }

            TempData["StatusMessage"] = "La formation a été supprimée.";
            return RedirectToAction(nameof(Index));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "La formation a été supprimée logiquement car elle possède des inscriptions.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Course?> GetOwnedCourseAsync(int id, string? userId, CancellationToken cancellationToken)
    {
        if (userId is null)
        {
            return Task.FromResult<Course?>(null);
        }

        return dbContext.Courses
            .Include(course => course.Category)
            .FirstOrDefaultAsync(course => course.Id == id && course.InstructorId == userId, cancellationToken);
    }

    private async Task PopulateCategoriesAsync(CourseFormViewModel model, CancellationToken cancellationToken)
    {
        model.Categories = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new SelectListItem(category.Name, category.Id.ToString(), category.Id == model.CategoryId))
            .ToListAsync(cancellationToken);
    }

    private async Task ValidateFormAsync(CourseFormViewModel model, CancellationToken cancellationToken)
    {
        if (!await dbContext.Categories.AnyAsync(category => category.Id == model.CategoryId, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "La catégorie sélectionnée n’existe pas.");
        }

        if (model.Image is not null && !await IsValidImageAsync(model.Image))
        {
            ModelState.AddModelError(nameof(model.Image), "Choisissez une image JPEG, PNG ou WEBP de 5 Mo maximum.");
        }
    }

    private static async Task<bool> IsValidImageAsync(IFormFile image)
    {
        if (image.Length is <= 0 or > MaxImageSize)
        {
            return false;
        }

        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var contentType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };
        if (contentType is null || !string.Equals(image.ContentType, contentType, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var header = new byte[12];
        await using var stream = image.OpenReadStream();
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var count = await stream.ReadAsync(header.AsMemory(bytesRead));
            if (count == 0)
            {
                break;
            }

            bytesRead += count;
        }

        return extension switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => bytesRead >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }

    private async Task<string> SaveImageAsync(IFormFile image, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(environment.WebRootPath, "uploads", "courses");
        Directory.CreateDirectory(directory);
        var filePath = Path.Combine(directory, fileName);
        await using var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await image.CopyToAsync(stream, cancellationToken);
        return $"/uploads/courses/{fileName}";
    }

    private void DeleteImage(string imageUrl)
    {
        const string prefix = "/uploads/courses/";
        if (!imageUrl.StartsWith(prefix, StringComparison.Ordinal))
        {
            return;
        }

        var fileName = imageUrl[prefix.Length..];
        if (string.IsNullOrWhiteSpace(fileName) || Path.GetFileName(fileName) != fileName)
        {
            return;
        }

        var path = Path.Combine(environment.WebRootPath, "uploads", "courses", fileName);
        if (System.IO.File.Exists(path))
        {
            System.IO.File.Delete(path);
        }
    }
}
