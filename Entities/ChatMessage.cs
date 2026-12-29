using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class ChatMessage
{
    public int Id { get; set; }

    public int ConversationId { get; set; }

    [Required]
    [StringLength(20)]
    public string Role { get; set; } = string.Empty;

    [Required]
    [StringLength(4000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ChatConversation Conversation { get; set; } = null!;
}
