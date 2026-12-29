using System.ComponentModel.DataAnnotations;

namespace ElkortihYassine_MVC.Entities;

public class ChatConversation
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
