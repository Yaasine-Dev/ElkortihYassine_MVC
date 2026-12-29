using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Certificates;
using ElkortihYassine_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize(Roles = UserRoles.Student)]
public class CertificatesController(ApplicationDbContext dbContext, ICertificateService certificateService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (studentId is null)
        {
            return Challenge();
        }

        var enrolledCourses = await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId)
            .Select(enrollment => new CertificateListItemViewModel
            {
                CourseId = enrollment.CourseId,
                CourseTitle = enrollment.Course.Title,
                ProgressPercent = enrollment.ProgressPercent,
                CanRequestCertificate = enrollment.ProgressPercent >= 100 &&
                    !enrollment.Course.Chapters.SelectMany(chapter => chapter.Quizzes)
                        .Any(quiz => !quiz.Attempts.Any(attempt => attempt.StudentId == studentId && attempt.IsPassed)),
                HasCertificate = enrollment.Course.Certificates.Any(certificate => certificate.StudentId == studentId),
                CertificateId = enrollment.Course.Certificates
                    .Where(certificate => certificate.StudentId == studentId)
                    .Select(certificate => (int?)certificate.Id)
                    .FirstOrDefault(),
                CertificateNumber = enrollment.Course.Certificates
                    .Where(certificate => certificate.StudentId == studentId)
                    .Select(certificate => certificate.CertificateNumber)
                    .FirstOrDefault(),
                IssuedAt = enrollment.Course.Certificates
                    .Where(certificate => certificate.StudentId == studentId)
                    .Select(certificate => (DateTime?)certificate.IssuedAt)
                    .FirstOrDefault()
            })
            .OrderBy(item => item.CourseTitle)
            .ToListAsync(cancellationToken);

        return View(enrolledCourses);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(int courseId, CancellationToken cancellationToken)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (studentId is null)
        {
            return Challenge();
        }

        var certificate = await certificateService.IssueAsync(studentId, courseId, cancellationToken);
        if (certificate is null)
        {
            TempData["ErrorMessage"] = "Le certificat sera disponible lorsque votre progression atteindra 100 % et que vous aurez réussi tous les quiz de la formation.";
            return RedirectToAction(nameof(Index));
        }

        TempData["StatusMessage"] = "Votre certificat est prêt à être téléchargé.";
        return RedirectToAction(nameof(Download), new { id = certificate.Id });
    }

    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (studentId is null)
        {
            return Challenge();
        }

        var pdf = await certificateService.GeneratePdfAsync(id, studentId, cancellationToken);
        return pdf is null
            ? NotFound()
            : File(pdf, "application/pdf", $"certificat-{id}.pdf");
    }
}
