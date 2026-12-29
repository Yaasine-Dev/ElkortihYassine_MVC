using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Models.Learning;

public sealed class ChapterFormViewModel
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(200)]
    [Display(Name = "Titre du chapitre")]
    public string Title { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    [Display(Name = "Ordre d’affichage")]
    public int Order { get; set; }
}
