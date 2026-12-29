using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Certificate
{
    public int Id { get; set; }

    [Required]
    [StringLength(64)]
    public string CertificateNumber { get; set; } = string.Empty;

    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

    [Required]
    public string StudentId { get; set; } = string.Empty;

    public int CourseId { get; set; }

    public ApplicationUser Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
}
