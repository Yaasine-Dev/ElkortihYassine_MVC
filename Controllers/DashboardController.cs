using System.Globalization;
using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize]
public class DashboardController(ApplicationDbContext dbContext) : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole(UserRoles.Admin))
        {
            return RedirectToAction(nameof(Admin));
        }

        return User.IsInRole(UserRoles.Instructor)
            ? RedirectToAction(nameof(Instructor))
            : RedirectToAction(nameof(Student));
    }

    [Authorize(Roles = UserRoles.Student)]
    public async Task<IActionResult> Student(CancellationToken cancellationToken)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (studentId is null)
        {
            return Challenge();
        }

        var ongoingCourses = await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId && enrollment.ProgressPercent < 100)
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .Select(enrollment => new StudentDashboardCourseViewModel
            {
                CourseId = enrollment.CourseId,
                Title = enrollment.Course.Title,
                ProgressPercent = enrollment.ProgressPercent
            })
            .ToListAsync(cancellationToken);
        var certificates = await dbContext.Certificates
            .AsNoTracking()
            .Where(certificate => certificate.StudentId == studentId)
            .OrderByDescending(certificate => certificate.IssuedAt)
            .Select(certificate => new StudentDashboardCertificateViewModel
            {
                Id = certificate.Id,
                CertificateNumber = certificate.CertificateNumber,
                CourseTitle = certificate.Course.Title,
                IssuedAt = certificate.IssuedAt
            })
            .ToListAsync(cancellationToken);

        return View(new StudentDashboardViewModel { OngoingCourses = ongoingCourses, Certificates = certificates });
    }

    [Authorize(Roles = UserRoles.Instructor)]
    public async Task<IActionResult> Instructor(CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (instructorId is null)
        {
            return Challenge();
        }

        var courses = await dbContext.Courses
            .AsNoTracking()
            .Where(course => course.InstructorId == instructorId)
            .OrderBy(course => course.Title)
            .Select(course => new InstructorCourseDashboardViewModel
            {
                CourseId = course.Id,
                Title = course.Title,
                EnrollmentCount = course.Enrollments.Count,
                SimulatedRevenue = course.Price * course.Enrollments.Count,
                AverageRating = course.Reviews.Average(review => (double?)review.Rating) ?? 0,
                ReviewCount = course.Reviews.Count
            })
            .ToListAsync(cancellationToken);

        return View(new InstructorDashboardViewModel
        {
            TotalEnrollments = courses.Sum(course => course.EnrollmentCount),
            SimulatedRevenue = courses.Sum(course => course.SimulatedRevenue),
            Courses = courses
        });
    }

    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> Admin(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var firstMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var enrollmentDates = await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.EnrolledAt >= firstMonth)
            .Select(enrollment => enrollment.EnrolledAt)
            .ToListAsync(cancellationToken);
        var monthlyCounts = enrollmentDates
            .GroupBy(date => new { date.Year, date.Month })
            .ToDictionary(group => (group.Key.Year, group.Key.Month), group => group.Count());
        var monthStarts = Enumerable.Range(0, 12).Select(offset => firstMonth.AddMonths(offset)).ToList();

        return View(new AdminDashboardViewModel
        {
            UserCount = await dbContext.Users.CountAsync(cancellationToken),
            CourseCount = await dbContext.Courses.CountAsync(cancellationToken),
            EnrollmentCount = await dbContext.Enrollments.CountAsync(cancellationToken),
            MonthLabels = monthStarts.Select(date => date.ToString("MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))).ToList(),
            MonthlyEnrollments = monthStarts.Select(date => monthlyCounts.GetValueOrDefault((date.Year, date.Month))).ToList()
        });
    }
}
