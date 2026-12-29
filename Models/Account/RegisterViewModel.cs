using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Models.Account;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [StringLength(200, ErrorMessage = "Le nom ne peut pas dépasser 200 caractères.")]
    [Display(Name = "Nom complet")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "L’adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Saisissez une adresse e-mail valide.")]
    [StringLength(320)]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères.")]
    [Display(Name = "Mot de passe")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirmez votre mot de passe.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choisissez un type de compte.")]
    [RegularExpression("^(Student|Instructor)$", ErrorMessage = "Choisissez Apprenant ou Formateur.")]
    [Display(Name = "Type de compte")]
    public string Role { get; set; } = UserRoles.Student;
}
