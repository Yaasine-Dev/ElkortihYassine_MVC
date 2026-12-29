namespace ElkortihYassine_MVC.Models.Learning;

public sealed class CurriculumViewModel
{
    public int CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public IReadOnlyList<CurriculumChapterViewModel> Chapters { get; init; } = [];
}

public sealed class CurriculumChapterViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public int Order { get; init; }
    public IReadOnlyList<CurriculumLessonViewModel> Lessons { get; init; } = [];
}

public sealed class CurriculumLessonViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public int Order { get; init; }
    public int Duration { get; init; }
}
