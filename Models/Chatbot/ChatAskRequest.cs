using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Models.Chatbot;

public sealed class ChatAskRequest
{
    public int? ConversationId { get; set; }

    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Message { get; set; } = string.Empty;

    public int? LessonId { get; set; }

    [StringLength(20)]
    public string? LessonAction { get; set; }
}
