using ElkortihYassine_MVC.Models.Chatbot;

namespace ElkortihYassine_MVC.Services;

public interface IChatbotService
{
    Task<ChatbotReply> ReplyAsync(
        int conversationId,
        string? lessonContext = null,
        string? lessonAction = null,
        CancellationToken cancellationToken = default);
}
