using ElkortihYassine_MVC.Data;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Services;

public sealed class ProgressService(ApplicationDbContext dbContext) : IProgressService
{
    public async Task<decimal> RecalculateAsync(int enrollmentId, CancellationToken cancellationToken = default)
    {
        var enrollment = await dbContext.Enrollments
            .Include(item => item.Course)
            .FirstOrDefaultAsync(item => item.Id == enrollmentId, cancellationToken)
            ?? throw new InvalidOperationException("L’inscription n’existe plus.");

        var totalLessons = await dbContext.Lessons
            .Where(lesson => lesson.Chapter.CourseId == enrollment.CourseId)
            .CountAsync(cancellationToken);

        var completedLessons = await dbContext.LessonProgresses
            .Where(progress => progress.EnrollmentId == enrollmentId && progress.IsCompleted &&
                progress.Lesson.Chapter.CourseId == enrollment.CourseId)
            .CountAsync(cancellationToken);

        enrollment.ProgressPercent = totalLessons == 0
            ? 0
            : Math.Round(completedLessons * 100m / totalLessons, 2);

        await dbContext.SaveChangesAsync(cancellationToken);
        return enrollment.ProgressPercent;
    }
}
