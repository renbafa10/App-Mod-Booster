namespace ExpenseManagement.Services;

public interface IChatService
{
    Task<string> GetChatResponseAsync(string message, List<ChatMessage> history);
}

public record ChatMessage(string Role, string Content);
