using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize(Roles = UserRoles.Admin)]
public class AdminController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : Controller
{
    public IActionResult Index() => RedirectToAction(nameof(Users));

    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        var users = await userManager.Users
            .AsNoTracking()
            .Select(user => new AdminUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                IsActive = user.IsActive,
                Role = (from userRole in dbContext.UserRoles
                        join role in dbContext.Roles on userRole.RoleId equals role.Id
                        where userRole.UserId == user.Id
                        select role.Name).FirstOrDefault() ?? "Aucun rôle"
            })
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);

        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(string id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (id == userManager.GetUserId(User))
        {
            TempData["ErrorMessage"] = "Vous ne pouvez pas désactiver votre propre compte administrateur.";
            return RedirectToAction(nameof(Users));
        }

        if (user.IsActive && await IsLastActiveAdminAsync(user))
        {
            TempData["ErrorMessage"] = "Le dernier compte administrateur actif ne peut pas être désactivé.";
            return RedirectToAction(nameof(Users));
        }

        user.IsActive = !user.IsActive;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Users));
        }

        var stampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            TempData["ErrorMessage"] = string.Join(" ", stampResult.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Users));
        }

        TempData["StatusMessage"] = user.IsActive ? "Le compte a été activé." : "Le compte a été désactivé.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string id, string role, CancellationToken cancellationToken)
    {
        if (role is not (UserRoles.Admin or UserRoles.Instructor or UserRoles.Student) || !await roleManager.RoleExistsAsync(role))
        {
            return BadRequest();
        }

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        if (id == userManager.GetUserId(User) && role != UserRoles.Admin)
        {
            TempData["ErrorMessage"] = "Vous ne pouvez pas retirer votre propre rôle administrateur.";
            return RedirectToAction(nameof(Users));
        }

        if (currentRoles.Contains(UserRoles.Admin, StringComparer.Ordinal) && role != UserRoles.Admin && await IsLastActiveAdminAsync(user))
        {
            TempData["ErrorMessage"] = "Le rôle du dernier administrateur actif ne peut pas être modifié.";
            return RedirectToAction(nameof(Users));
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        if (currentRoles.Count > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                TempData["ErrorMessage"] = string.Join(" ", removeResult.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(Users));
            }
        }

        var addResult = await userManager.AddToRoleAsync(user, role);
        if (!addResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["ErrorMessage"] = string.Join(" ", addResult.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Users));
        }

        await transaction.CommitAsync(cancellationToken);
        TempData["StatusMessage"] = $"Le rôle de {user.FullName} est maintenant « {role} ».";
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Courses(CancellationToken cancellationToken)
    {
        var courses = await dbContext.Courses
            .AsNoTracking()
            .OrderByDescending(course => course.CreatedAt)
            .Select(course => new AdminCourseViewModel
            {
                Id = course.Id,
                Title = course.Title,
                InstructorName = course.Instructor == null ? "Formateur supprimé" : course.Instructor.FullName,
                IsPublished = course.IsPublished,
                IsDeleted = course.IsDeleted,
                EnrollmentCount = course.Enrollments.Count
            })
            .ToListAsync(cancellationToken);
        return View(courses);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCoursePublication(int id, bool publish, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        if (course.IsDeleted && publish)
        {
            TempData["ErrorMessage"] = "Restaurez d’abord cette formation avant de la publier.";
            return RedirectToAction(nameof(Courses));
        }

        course.IsPublished = publish;
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = publish ? "La formation a été publiée." : "La formation a été dépubliée.";
        return RedirectToAction(nameof(Courses));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCourseRemoval(int id, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        course.IsDeleted = !course.IsDeleted;
        if (course.IsDeleted)
        {
            course.IsPublished = false;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = course.IsDeleted ? "La formation a été retirée du catalogue." : "La formation a été restaurée en brouillon.";
        return RedirectToAction(nameof(Courses));
    }

    public async Task<IActionResult> Reviews(CancellationToken cancellationToken)
    {
        var reviews = await dbContext.Reviews
            .AsNoTracking()
            .OrderByDescending(review => review.CreatedAt)
            .Select(review => new AdminReviewViewModel
            {
                Id = review.Id,
                CourseTitle = review.Course.Title,
                StudentName = review.Student.FullName,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            })
            .ToListAsync(cancellationToken);
        return View(reviews);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id, CancellationToken cancellationToken)
    {
        var review = await dbContext.Reviews.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (review is null)
        {
            return NotFound();
        }

        dbContext.Reviews.Remove(review);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "L’avis a été retiré.";
        return RedirectToAction(nameof(Reviews));
    }

    private async Task<bool> IsLastActiveAdminAsync(ApplicationUser target)
    {
        if (!await userManager.IsInRoleAsync(target, UserRoles.Admin))
        {
            return false;
        }

        var activeAdminCount = (await userManager.GetUsersInRoleAsync(UserRoles.Admin)).Count(user => user.IsActive);
        return activeAdminCount <= 1;
    }
}
