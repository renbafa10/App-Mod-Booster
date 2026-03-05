using ExpenseApp.Models;

namespace ExpenseApp.Services;

public interface IExpenseService
{
    Task<List<Expense>> GetAllExpensesAsync();
    Task<List<Expense>> GetExpensesByUserAsync(int userId);
    Task<List<Expense>> GetPendingExpensesAsync();
    Task<Expense?> GetExpenseByIdAsync(int expenseId);
    Task<int> CreateExpenseAsync(CreateExpenseRequest request);
    Task<bool> SubmitExpenseAsync(int expenseId);
    Task<bool> ApproveExpenseAsync(int expenseId, int reviewedBy);
    Task<bool> RejectExpenseAsync(int expenseId, int reviewedBy);
    Task<List<Category>> GetCategoriesAsync();
    Task<List<User>> GetUsersAsync();
    Task<List<ExpenseStatus>> GetExpenseStatusesAsync();
    Task<User?> GetUserByIdAsync(int userId);

    /// <summary>Last error message from a failed DB operation, or null if healthy.</summary>
    string? LastErrorMessage { get; }
}
