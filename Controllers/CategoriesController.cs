using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models.Categories;
using ElkortihYassine_MVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize(Roles = UserRoles.Admin)]
public class CategoriesController(ApplicationDbContext dbContext) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var categories = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);
        return View(categories);
    }

    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        var categoryName = model.Name?.Trim() ?? string.Empty;
        if (await dbContext.Categories.AnyAsync(category => category.Name == categoryName, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Name), "Une catégorie porte déjà ce nom.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        dbContext.Categories.Add(new Category { Name = categoryName, Description = model.Description?.Trim() });
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "La catégorie a été créée.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return category is null
            ? NotFound()
            : View(new CategoryFormViewModel { Id = category.Id, Name = category.Name, Description = category.Description });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var category = await dbContext.Categories.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        var categoryName = model.Name?.Trim() ?? string.Empty;
        if (await dbContext.Categories.AnyAsync(item => item.Id != id && item.Name == categoryName, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Name), "Une catégorie porte déjà ce nom.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        category.Name = categoryName;
        category.Description = model.Description?.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "La catégorie a été modifiée.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var category = await dbContext.Categories.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        if (await dbContext.Courses.AnyAsync(course => course.CategoryId == id, cancellationToken))
        {
            TempData["ErrorMessage"] = "Cette catégorie est utilisée par des formations et ne peut pas être supprimée.";
            return RedirectToAction(nameof(Index));
        }

        dbContext.Categories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "La catégorie a été supprimée.";
        return RedirectToAction(nameof(Index));
    }
}
