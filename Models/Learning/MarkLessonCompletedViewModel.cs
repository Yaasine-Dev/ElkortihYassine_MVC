using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Models.Learning;

public sealed class MarkLessonCompletedViewModel
{
    [Range(1, int.MaxValue)]
    public int LessonId { get; set; }
}
