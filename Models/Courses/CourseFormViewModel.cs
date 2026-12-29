using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ElkortihYassine_MVC.Models.Courses;

public sealed class CourseFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(200)]
    [Display(Name = "Titre")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Indiquez le niveau du cours.")]
    [StringLength(50)]
    [Display(Name = "Niveau")]
    public string Level { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indiquez la langue du cours.")]
    [StringLength(50)]
    [Display(Name = "Langue")]
    public string Language { get; set; } = string.Empty;

    [Range(0, 1000000, ErrorMessage = "Le prix doit être positif.")]
    [Display(Name = "Prix (€)")]
    public decimal Price { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choisissez une catégorie.")]
    [Display(Name = "Catégorie")]
    public int CategoryId { get; set; }

    [Display(Name = "Image du cours (JPEG, PNG ou WEBP, 5 Mo maximum)")]
    public IFormFile? Image { get; set; }

    public string? CurrentImageUrl { get; set; }
    public IReadOnlyList<SelectListItem> Categories { get; set; } = [];
}
