using System.Diagnostics;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Courses;
using ElkortihYassine_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ElkortihYassine_MVC.Controllers;

public class HomeController(ILogger<HomeController> logger, ICourseService courseService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var catalog = await courseService.SearchAsync(new CourseCatalogQuery
        {
            Page = 1,
            PageSize = 3,
            SortBy = "rating"
        }, cancellationToken);

        return View(new HomeIndexViewModel
        {
            FeaturedCourses = catalog.Courses,
            PublishedCourseCount = catalog.TotalItems,
            CategoryCount = catalog.Categories.Count
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var exception = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Error;
        if (exception is not null)
        {
            logger.LogError(exception, "Erreur non gérée pendant la requête {RequestId}.", HttpContext.TraceIdentifier);
        }

        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusCodeError(int code)
    {
        if (code is < StatusCodes.Status400BadRequest or > 599)
        {
            return BadRequest();
        }

        Response.StatusCode = code;
        var errorModel = new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier };
        return code switch
        {
            StatusCodes.Status404NotFound => View("NotFound"),
            >= StatusCodes.Status500InternalServerError => View("ServerError", errorModel),
            _ => View("Error", errorModel)
        };
    }
}
