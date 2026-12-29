using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class Category
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}