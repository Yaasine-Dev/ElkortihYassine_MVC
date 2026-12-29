using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Models.Reviews;

public sealed class ReviewFormViewModel
{
    public int CourseId { get; set; }

    public string CourseTitle { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Choisissez une note entre 1 et 5.")]
    [Display(Name = "Votre note")]
    public int Rating { get; set; }

    [StringLength(2000, ErrorMessage = "Le commentaire ne peut pas dépasser 2 000 caractères.")]
    [Display(Name = "Commentaire (facultatif)")]
    public string? Comment { get; set; }
}
