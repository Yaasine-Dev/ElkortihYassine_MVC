using System.Security.Claims;
using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models.Chatbot;
using ElkortihYassine_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Controllers;

[Authorize]
[Route("Chatbot")]
public class ChatbotController(ApplicationDbContext dbContext, IChatbotService chatbotService) : Controller
{
    [HttpGet("History")]
    [Produces("application/json")]
    public async Task<IActionResult> History(int? conversationId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        var conversationQuery = dbContext.ChatConversations.AsNoTracking().Where(item => item.UserId == userId);
        var conversation = conversationId.HasValue
            ? await conversationQuery.FirstOrDefaultAsync(item => item.Id == conversationId.Value, cancellationToken)
            : await conversationQuery.OrderByDescending(item => item.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (conversation is null)
        {
            return Ok(new { conversationId = (int?)null, messages = Array.Empty<object>() });
        }

        var history = await dbContext.ChatMessages
            .AsNoTracking()
            .Where(message => message.ConversationId == conversation.Id)
            .OrderByDescending(message => message.CreatedAt)
            .ThenByDescending(message => message.Id)
            .Take(100)
            .OrderBy(message => message.CreatedAt)
            .ThenBy(message => message.Id)
            .Select(message => new { role = message.Role, content = message.Content })
            .ToListAsync(cancellationToken);

        return Ok(new { conversationId = conversation.Id, messages = history });
    }

    [HttpPost("Ask")]
    [EnableRateLimiting("ChatbotPerUser")]
    [RequestSizeLimit(16384)]
    [ValidateAntiForgeryToken]
    [Consumes("application/json")]
    [Produces("application/json")]
    public async Task<IActionResult> Ask([FromBody] ChatAskRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        string? lessonContext = null;
        if (request.LessonId.HasValue)
        {
            if (request.LessonAction is not ("explain" or "summarize"))
            {
                return BadRequest(new { message = "Action de leçon invalide." });
            }

            var lesson = await dbContext.Lessons
                .AsNoTracking()
                .Where(item => item.Id == request.LessonId.Value)
                .Select(item => new
                {
                    item.Title,
                    item.Type,
                    item.Content,
                    CourseId = item.Chapter.CourseId
                })
                .FirstOrDefaultAsync(cancellationToken);
            if (lesson is null)
            {
                return NotFound(new { message = "Cette leçon est introuvable." });
            }

            if (!await dbContext.Enrollments.AnyAsync(
                    enrollment => enrollment.StudentId == userId && enrollment.CourseId == lesson.CourseId,
                    cancellationToken))
            {
                return Forbid();
            }

            var lessonContent = string.IsNullOrWhiteSpace(lesson.Content)
                ? "Aucun texte de leçon n’est disponible dans la plateforme pour ce contenu."
                : lesson.Content.Length <= 6000 ? lesson.Content : lesson.Content[..6000];
            lessonContext = $"Titre : {lesson.Title}\nType : {lesson.Type}\nContenu : {lessonContent}";
        }
        else if (request.LessonAction is not null)
        {
            return BadRequest(new { message = "Une leçon doit être sélectionnée pour cette action." });
        }

        ChatConversation? conversation;
        if (request.ConversationId.HasValue)
        {
            conversation = await dbContext.ChatConversations
                .FirstOrDefaultAsync(item => item.Id == request.ConversationId.Value && item.UserId == userId, cancellationToken);
            if (conversation is null)
            {
                return NotFound(new { message = "Cette conversation est introuvable." });
            }
        }
        else
        {
            conversation = new ChatConversation { UserId = userId, CreatedAt = DateTime.UtcNow };
            dbContext.ChatConversations.Add(conversation);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var userMessage = new ChatMessage
        {
            ConversationId = conversation.Id,
            Role = "user",
            Content = request.Message.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        dbContext.ChatMessages.Add(userMessage);
        await dbContext.SaveChangesAsync(cancellationToken);

        var reply = await chatbotService.ReplyAsync(conversation.Id, lessonContext, request.LessonAction, cancellationToken);
        var assistantMessage = new ChatMessage
        {
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = reply.Content.Length <= 4000 ? reply.Content : reply.Content[..3997] + "...",
            CreatedAt = DateTime.UtcNow
        };
        dbContext.ChatMessages.Add(assistantMessage);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            conversationId = conversation.Id,
            message = assistantMessage.Content,
            isFallback = reply.IsFallback
        });
    }

    [HttpPost("Clear")]
    [ValidateAntiForgeryToken]
    [Consumes("application/json")]
    [Produces("application/json")]
    public async Task<IActionResult> Clear([FromBody] ChatClearRequest request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Challenge();
        }

        if (!request.ConversationId.HasValue)
        {
            return Ok(new { cleared = true });
        }

        var conversation = await dbContext.ChatConversations
            .FirstOrDefaultAsync(item => item.Id == request.ConversationId.Value && item.UserId == userId, cancellationToken);
        if (conversation is null)
        {
            return NotFound(new { message = "Cette conversation est introuvable." });
        }

        dbContext.ChatConversations.Remove(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { cleared = true });
    }
}
