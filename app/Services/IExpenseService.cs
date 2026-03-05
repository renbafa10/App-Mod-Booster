using ExpenseManagement.Models;

namespace ExpenseManagement.Services;

public interface IExpenseService
{
    Task<(IEnumerable<Expense> Expenses, Exception? Error)> GetAllExpensesAsync();
    Task<(IEnumerable<Expense> Expenses, Exception? Error)> GetExpensesByUserAsync(int userId);
    Task<(IEnumerable<Expense> Expenses, Exception? Error)> GetExpensesByStatusAsync(int statusId);
    Task<(Expense? Expense, Exception? Error)> GetExpenseByIdAsync(int expenseId);
    Task<(bool Success, Exception? Error)> CreateExpenseAsync(CreateExpenseRequest request);
    Task<(bool Success, Exception? Error)> UpdateExpenseStatusAsync(UpdateExpenseStatusRequest request);
    Task<(IEnumerable<User> Users, Exception? Error)> GetUsersAsync();
    Task<(IEnumerable<ExpenseCategory> Categories, Exception? Error)> GetExpenseCategoriesAsync();
    Task<(IEnumerable<ExpenseStatus> Statuses, Exception? Error)> GetExpenseStatusesAsync();
    Task<(IEnumerable<Expense> Expenses, Exception? Error)> GetPendingExpensesForManagerAsync(int managerId);
}
