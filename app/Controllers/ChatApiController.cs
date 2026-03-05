using Microsoft.AspNetCore.Mvc;
using ExpenseManagement.Services;

namespace ExpenseManagement.Controllers;

/// <summary>Provides AI chat endpoints backed by Azure OpenAI function calling.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ChatApiController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatApiController(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>Send a message to the AI assistant and receive a response.</summary>
    /// <param name="request">The chat request containing the user message and conversation history.</param>
    /// <returns>An object containing the AI-generated response string.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { error = "Message cannot be empty." });

        var response = await _chatService.GetChatResponseAsync(
            request.Message,
            request.History ?? []);

        return Ok(new ChatResponse(response));
    }
}

/// <summary>Represents an inbound chat request.</summary>
public record ChatRequest(string Message, List<ChatMessage>? History);

/// <summary>Represents the AI chat response.</summary>
public record ChatResponse(string Response);
