using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ElkortihYassine_MVC.Models.Account;

public class ProfileViewModel
{
    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [StringLength(200, ErrorMessage = "Le nom ne peut pas dépasser 200 caractères.")]
    [Display(Name = "Nom complet")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "La biographie ne peut pas dépasser 1 000 caractères.")]
    [Display(Name = "Biographie")]
    public string? Bio { get; set; }

    [Display(Name = "Photo de profil (JPEG, PNG ou WEBP, 2 Mo maximum)")]
    public IFormFile? Photo { get; set; }

    public string? PhotoUrl { get; set; }
}
