using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ElkortihYassine_MVC.Models.Learning;

public sealed class LessonFormViewModel
{
    public int Id { get; set; }
    public int ChapterId { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(200)]
    [Display(Name = "Titre de la leçon")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choisissez le type de leçon.")]
    [RegularExpression("^(VideoUrl|Text|Pdf)$", ErrorMessage = "Type de leçon invalide.")]
    [Display(Name = "Type de contenu")]
    public string Type { get; set; } = "Text";

    [Url(ErrorMessage = "Saisissez une URL valide.")]
    [StringLength(500)]
    [Display(Name = "URL de la vidéo (HTTP ou HTTPS)")]
    public string? ContentUrl { get; set; }

    [StringLength(50000)]
    [Display(Name = "Contenu textuel")]
    public string? Content { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Durée (minutes)")]
    public int Duration { get; set; }

    [Range(0, int.MaxValue)]
    [Display(Name = "Ordre d’affichage")]
    public int Order { get; set; }

    [Display(Name = "Document PDF (10 Mo maximum)")]
    public IFormFile? PdfFile { get; set; }

    public string? ExistingPdfFileName { get; set; }
    public IReadOnlyList<SelectListItem> Chapters { get; set; } = [];
}
