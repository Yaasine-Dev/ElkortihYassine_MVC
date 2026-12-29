using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Models.Categories;

public sealed class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom de la catégorie est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}
