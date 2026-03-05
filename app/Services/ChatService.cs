using Azure.AI.OpenAI;
using Azure.Identity;
using ExpenseManagement.Models;
using OpenAI.Chat;
using System.Text.Json;

namespace ExpenseManagement.Services;

public class ChatService : IChatService
{
    private readonly IExpenseService _expenseService;
    private readonly IDummyDataService _dummyDataService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ChatService> _logger;

    private const string SystemPrompt =
        "You are an AI assistant for the Expense Management system. " +
        "You have access to functions to help manage expenses. " +
        "You can retrieve expenses, create new ones, submit them for review, and approve or reject them. " +
        "You can also look up users and expense categories. " +
        "When displaying amounts always format as pounds sterling (e.g. £12.50). " +
        "Be concise, helpful, and use the available functions to provide accurate, live data.";

    public ChatService(
        IExpenseService expenseService,
        IDummyDataService dummyDataService,
        IConfiguration configuration,
        ILogger<ChatService> logger)
    {
        _expenseService = expenseService;
        _dummyDataService = dummyDataService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> GetChatResponseAsync(string message, List<ChatMessage> history)
    {
        var endpoint = _configuration["OpenAI:Endpoint"];
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return "GenAI services are not currently deployed. " +
                   "To enable the AI chat feature, configure an Azure OpenAI endpoint via the `OpenAI:Endpoint` setting.";
        }

        try
        {
            var deploymentName = _configuration["OpenAI:DeploymentName"] ?? "gpt-4o";
            var managedIdentityClientId = _configuration["ManagedIdentityClientId"];
            Azure.Core.TokenCredential credential = !string.IsNullOrWhiteSpace(managedIdentityClientId)
                ? new ManagedIdentityCredential(managedIdentityClientId)
                : new DefaultAzureCredential();

            var azureClient = new AzureOpenAIClient(new Uri(endpoint), credential);
            var chatClient = azureClient.GetChatClient(deploymentName);

            var messages = new List<OpenAI.Chat.ChatMessage> { new SystemChatMessage(SystemPrompt) };
            foreach (var h in history)
            {
                if (h.Role == "user")
                    messages.Add(new UserChatMessage(h.Content));
                else if (h.Role == "assistant")
                    messages.Add(new AssistantChatMessage(h.Content));
            }
            messages.Add(new UserChatMessage(message));

            var options = new ChatCompletionOptions();
            foreach (var tool in BuildTools())
                options.Tools.Add(tool);

            // Function-calling orchestration loop
            while (true)
            {
                ChatCompletion completion = await chatClient.CompleteChatAsync(messages, options);

                if (completion.FinishReason == ChatFinishReason.ToolCalls)
                {
                    messages.Add(new AssistantChatMessage(completion));
                    foreach (var toolCall in completion.ToolCalls)
                    {
                        var result = await ExecuteToolAsync(toolCall);
                        messages.Add(new ToolChatMessage(toolCall.Id, result));
                    }
                }
                else
                {
                    return completion.Content.Count > 0 ? completion.Content[0].Text : string.Empty;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error communicating with Azure OpenAI");
            return "I'm sorry, I encountered an error while processing your request. Please try again.";
        }
    }

    // ── Tool Definitions ──────────────────────────────────────────────────────

    private static IEnumerable<ChatTool> BuildTools() =>
    [
        ChatTool.CreateFunctionTool(
            "get_all_expenses",
            "Get all expenses, optionally filtered by status name",
            BinaryData.FromString("""
            {
                "type": "object",
                "properties": {
                    "status": {
                        "type": "string",
                        "enum": ["Draft", "Submitted", "Approved", "Rejected"],
                        "description": "Optional status to filter by"
                    }
                }
            }
            """)),

        ChatTool.CreateFunctionTool(
            "get_expenses_by_user",
            "Get all expenses submitted by a specific user",
            BinaryData.FromString("""
            {
                "type": "object",
                "properties": {
                    "userId": { "type": "integer", "description": "The user ID" }
                },
                "required": ["userId"]
            }
            """)),

        ChatTool.CreateFunctionTool(
            "get_expense_by_id",
            "Get a single expense by its ID",
            BinaryData.FromString("""
            {
                "type": "object",
                "properties": {
                    "expenseId": { "type": "integer", "description": "The expense ID" }
                },
                "required": ["expenseId"]
            }
            """)),

        ChatTool.CreateFunctionTool(
            "create_expense",
            "Create a new expense record",
            BinaryData.FromString("""
            {
                "type": "object",
                "properties": {
                    "userId":       { "type": "integer", "description": "ID of the user submitting the expense" },
                    "categoryId":   { "type": "integer", "description": "Expense category ID" },
                    "amountPounds": { "type": "number",  "description": "Amount in pounds sterling (e.g. 12.50)" },
                    "expenseDate":  { "type": "string",  "description": "Date of the expense in ISO 8601 format (YYYY-MM-DD)" },
                    "description":  { "type": "string",  "description": "Optional description of the expense" },
                    "receiptFile":  { "type": "string",  "description": "Optional receipt file path or reference" }
                },
                "required": ["userId", "categoryId", "amountPounds", "expenseDate"]
            }
            """)),

        ChatTool.CreateFunctionTool(
            "submit_expense",
            "Submit an expense for manager review",
            BinaryData.FromString("""
            {
                "type": "object",
                "properties": {
                    "expenseId": { "type": "integer", "description": "The expense ID to submit" }
                },
                "required": ["expenseId"]
            }
            """)),

        ChatTool.CreateFunctionTool(
            "approve_expense",
            "Approve an expense that is pending review",
            BinaryData.FromString("""
            {
                "type": "object",
                "properties": {
                    "expenseId":  { "type": "integer", "description": "The expense ID to approve" },
                    "reviewedBy": { "type": "integer", "description": "User ID of the manager approving the expense" }
                },
                "required": ["expenseId"]
            }
            """)),

        ChatTool.CreateFunctionTool(
            "reject_expense",
            "Reject an expense that is pending review",
            BinaryData.FromString("""
            {
                "type": "object",
                "properties": {
                    "expenseId":  { "type": "integer", "description": "The expense ID to reject" },
                    "reviewedBy": { "type": "integer", "description": "User ID of the manager rejecting the expense" }
                },
                "required": ["expenseId"]
            }
            """)),

        ChatTool.CreateFunctionTool(
            "get_users",
            "Get all users in the system",
            BinaryData.FromString("""{ "type": "object", "properties": {} }""")),

        ChatTool.CreateFunctionTool(
            "get_categories",
            "Get all expense categories",
            BinaryData.FromString("""{ "type": "object", "properties": {} }""")),

        ChatTool.CreateFunctionTool(
            "get_pending_expenses",
            "Get expenses that are pending manager review",
            BinaryData.FromString("""
            {
                "type": "object",
                "properties": {
                    "managerId": { "type": "integer", "description": "Optional manager user ID to filter pending expenses" }
                }
            }
            """)),
    ];

    // ── Tool Execution ────────────────────────────────────────────────────────

    private async Task<string> ExecuteToolAsync(ChatToolCall toolCall)
    {
        try
        {
            using var doc = JsonDocument.Parse(toolCall.FunctionArguments);
            var args = doc.RootElement;

            return toolCall.FunctionName switch
            {
                "get_all_expenses"    => await HandleGetAllExpenses(args),
                "get_expenses_by_user"=> await HandleGetExpensesByUser(args),
                "get_expense_by_id"   => await HandleGetExpenseById(args),
                "create_expense"      => await HandleCreateExpense(args),
                "submit_expense"      => await HandleSubmitExpense(args),
                "approve_expense"     => await HandleApproveExpense(args),
                "reject_expense"      => await HandleRejectExpense(args),
                "get_users"           => await HandleGetUsers(),
                "get_categories"      => await HandleGetCategories(),
                "get_pending_expenses"=> await HandleGetPendingExpenses(args),
                _                     => Serialize(new { error = $"Unknown function: {toolCall.FunctionName}" })
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing tool {FunctionName}", toolCall.FunctionName);
            return Serialize(new { error = ex.Message });
        }
    }

    private async Task<string> HandleGetAllExpenses(JsonElement args)
    {
        if (args.TryGetProperty("status", out var statusProp) &&
            statusProp.ValueKind == JsonValueKind.String)
        {
            var statusId = statusProp.GetString()?.ToLower() switch
            {
                "draft"     => 1,
                "submitted" => 2,
                "approved"  => 3,
                "rejected"  => 4,
                _ => (int?)null
            };

            if (statusId.HasValue)
            {
                var (filtered, err) = await _expenseService.GetExpensesByStatusAsync(statusId.Value);
                return Serialize(err != null
                    ? _dummyDataService.GetDummyExpenses().Where(e => e.StatusId == statusId.Value)
                    : filtered);
            }
        }

        var (expenses, error) = await _expenseService.GetAllExpensesAsync();
        return Serialize(error != null ? _dummyDataService.GetDummyExpenses() : expenses);
    }

    private async Task<string> HandleGetExpensesByUser(JsonElement args)
    {
        var userId = args.GetProperty("userId").GetInt32();
        var (expenses, error) = await _expenseService.GetExpensesByUserAsync(userId);
        return Serialize(error != null
            ? _dummyDataService.GetDummyExpenses().Where(e => e.UserId == userId)
            : expenses);
    }

    private async Task<string> HandleGetExpenseById(JsonElement args)
    {
        var expenseId = args.GetProperty("expenseId").GetInt32();
        var (expense, error) = await _expenseService.GetExpenseByIdAsync(expenseId);
        if (error != null)
        {
            var dummy = _dummyDataService.GetDummyExpenseById(expenseId);
            return dummy == null
                ? Serialize(new { error = "Expense not found" })
                : Serialize(dummy);
        }
        return expense == null
            ? Serialize(new { error = "Expense not found" })
            : Serialize(expense);
    }

    private async Task<string> HandleCreateExpense(JsonElement args)
    {
        var request = new CreateExpenseRequest
        {
            UserId     = args.GetProperty("userId").GetInt32(),
            CategoryId = args.GetProperty("categoryId").GetInt32(),
            AmountMinor = (int)Math.Round(args.GetProperty("amountPounds").GetDecimal() * 100),
            ExpenseDate = DateTime.Parse(args.GetProperty("expenseDate").GetString()!),
            Description = args.TryGetProperty("description", out var d) ? d.GetString() : null,
            ReceiptFile = args.TryGetProperty("receiptFile", out var r) ? r.GetString() : null
        };

        var (success, error) = await _expenseService.CreateExpenseAsync(request);
        return success
            ? Serialize(new { success = true, message = "Expense created successfully." })
            : Serialize(new { success = false, message = error?.Message ?? "Failed to create expense." });
    }

    private async Task<string> HandleSubmitExpense(JsonElement args)
    {
        var req = new UpdateExpenseStatusRequest
        {
            ExpenseId = args.GetProperty("expenseId").GetInt32(),
            StatusId  = 2
        };
        var (success, error) = await _expenseService.UpdateExpenseStatusAsync(req);
        return success
            ? Serialize(new { success = true, message = "Expense submitted for review." })
            : Serialize(new { success = false, message = error?.Message ?? "Failed to submit expense." });
    }

    private async Task<string> HandleApproveExpense(JsonElement args)
    {
        var req = new UpdateExpenseStatusRequest
        {
            ExpenseId  = args.GetProperty("expenseId").GetInt32(),
            StatusId   = 3,
            ReviewedBy = args.TryGetProperty("reviewedBy", out var rb) ? rb.GetInt32() : null
        };
        var (success, error) = await _expenseService.UpdateExpenseStatusAsync(req);
        return success
            ? Serialize(new { success = true, message = "Expense approved." })
            : Serialize(new { success = false, message = error?.Message ?? "Failed to approve expense." });
    }

    private async Task<string> HandleRejectExpense(JsonElement args)
    {
        var req = new UpdateExpenseStatusRequest
        {
            ExpenseId  = args.GetProperty("expenseId").GetInt32(),
            StatusId   = 4,
            ReviewedBy = args.TryGetProperty("reviewedBy", out var rb) ? rb.GetInt32() : null
        };
        var (success, error) = await _expenseService.UpdateExpenseStatusAsync(req);
        return success
            ? Serialize(new { success = true, message = "Expense rejected." })
            : Serialize(new { success = false, message = error?.Message ?? "Failed to reject expense." });
    }

    private async Task<string> HandleGetUsers()
    {
        var (users, error) = await _expenseService.GetUsersAsync();
        return Serialize(error != null ? _dummyDataService.GetDummyUsers() : users);
    }

    private async Task<string> HandleGetCategories()
    {
        var (categories, error) = await _expenseService.GetExpenseCategoriesAsync();
        return Serialize(error != null ? _dummyDataService.GetDummyCategories() : categories);
    }

    private async Task<string> HandleGetPendingExpenses(JsonElement args)
    {
        var managerId = args.TryGetProperty("managerId", out var mid) ? mid.GetInt32() : 0;
        var (expenses, error) = await _expenseService.GetPendingExpensesForManagerAsync(managerId);
        return Serialize(error != null
            ? _dummyDataService.GetDummyExpenses().Where(e => e.StatusId == 2)
            : expenses);
    }

    private static string Serialize<T>(T value) =>
        JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = false });
}
