using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ElkortihYassine_MVC.Entities;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Url]
    [StringLength(500)]
    public string? PhotoUrl { get; set; }

    [StringLength(1000)]
    public string? Bio { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Course> InstructedCourses { get; set; } = new List<Course>();
    public ICollection<QuizAttempt> QuizAttempts { get; set; } = new List<QuizAttempt>();
    public ICollection<Certificate> Certificates { get; set; } = new List<Certificate>();
}
