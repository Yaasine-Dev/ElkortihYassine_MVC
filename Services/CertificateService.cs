using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ElkortihYassine_MVC.Services;

public sealed class CertificateService(ApplicationDbContext dbContext) : ICertificateService
{
    public async Task<Certificate?> IssueAsync(string studentId, int courseId, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Certificates
            .FirstOrDefaultAsync(certificate => certificate.StudentId == studentId && certificate.CourseId == courseId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var enrollment = await dbContext.Enrollments
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.StudentId == studentId && item.CourseId == courseId && item.ProgressPercent >= 100, cancellationToken);
        if (enrollment is null)
        {
            return null;
        }

        var totalLessons = await dbContext.Lessons
            .CountAsync(lesson => lesson.Chapter.CourseId == courseId, cancellationToken);
        var completedLessons = await dbContext.LessonProgresses
            .CountAsync(progress => progress.EnrollmentId == enrollment.Id && progress.IsCompleted &&
                progress.Lesson.Chapter.CourseId == courseId, cancellationToken);
        if (totalLessons == 0 || completedLessons != totalLessons)
        {
            return null;
        }

        var quizIds = await dbContext.Quizzes
            .Where(quiz => quiz.Chapter.CourseId == courseId)
            .Select(quiz => quiz.Id)
            .ToListAsync(cancellationToken);
        if (quizIds.Count > 0)
        {
            var passedQuizIds = await dbContext.QuizAttempts
                .Where(attempt => attempt.StudentId == studentId && attempt.IsPassed && quizIds.Contains(attempt.QuizId))
                .Select(attempt => attempt.QuizId)
                .Distinct()
                .ToListAsync(cancellationToken);
            if (passedQuizIds.Count != quizIds.Count)
            {
                return null;
            }
        }

        var certificate = new Certificate
        {
            CertificateNumber = $"CERT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}".ToUpperInvariant(),
            IssuedAt = DateTime.UtcNow,
            StudentId = studentId,
            CourseId = courseId
        };
        dbContext.Certificates.Add(certificate);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return certificate;
        }
        catch (DbUpdateException)
        {
            var concurrentlyIssued = await dbContext.Certificates
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.StudentId == studentId && item.CourseId == courseId, cancellationToken);
            if (concurrentlyIssued is not null)
            {
                return concurrentlyIssued;
            }

            throw;
        }
    }

    public async Task<byte[]?> GeneratePdfAsync(int certificateId, string studentId, CancellationToken cancellationToken = default)
    {
        var certificate = await dbContext.Certificates
            .AsNoTracking()
            .Where(item => item.Id == certificateId && item.StudentId == studentId)
            .Select(item => new
            {
                item.CertificateNumber,
                item.IssuedAt,
                StudentName = item.Student.FullName,
                CourseTitle = item.Course.Title
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (certificate is null)
        {
            return null;
        }

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(48);
            page.DefaultTextStyle(style => style.FontSize(16).FontColor(Colors.Grey.Darken3));
            page.Content().Border(3).BorderColor(Colors.Indigo.Medium).Padding(40).Column(column =>
            {
                column.Spacing(24);
                column.Item().AlignCenter().Text("CERTIFICAT DE RÉUSSITE").FontSize(30).Bold().FontColor(Colors.Indigo.Darken2);
                column.Item().AlignCenter().Text("Ce certificat est décerné à").FontSize(16);
                column.Item().AlignCenter().Text(certificate.StudentName).FontSize(28).Bold();
                column.Item().AlignCenter().Text("pour avoir terminé avec succès la formation").FontSize(16);
                column.Item().AlignCenter().Text(certificate.CourseTitle).FontSize(22).Bold().FontColor(Colors.Indigo.Darken2);
                column.Item().AlignCenter().Text($"Délivré le {certificate.IssuedAt.ToLocalTime():dd MMMM yyyy}");
                column.Item().AlignCenter().Text($"Numéro du certificat : {certificate.CertificateNumber}").FontSize(11).FontColor(Colors.Grey.Medium);
            });
        })).GeneratePdf();
    }
}
