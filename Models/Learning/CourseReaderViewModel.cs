using ElkortihYassine_MVC.Entities;

namespace ElkortihYassine_MVC.Models.Learning;

public sealed class CourseReaderViewModel
{
    public Enrollment Enrollment { get; init; } = null!;
    public Lesson Lesson { get; init; } = null!;
    public IReadOnlyList<Lesson> Lessons { get; init; } = [];
    public IReadOnlyList<ReaderQuizViewModel> Quizzes { get; init; } = [];
    public IReadOnlySet<int> CompletedLessonIds { get; init; } = new HashSet<int>();
    public decimal ProgressPercent { get; init; }
    public int? PreviousLessonId { get; init; }
    public int? NextLessonId { get; init; }
}

public sealed class ReaderQuizViewModel
{
    public int Id { get; init; }
    public int ChapterId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ChapterTitle { get; init; } = string.Empty;
}
