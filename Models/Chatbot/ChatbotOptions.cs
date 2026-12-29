using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Models.Chatbot;

public sealed class ChatbotOptions
{
    public const string SectionName = "Chatbot";

    [Required]
    [Url]
    public string BaseUrl { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Model { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;
}
