using ExpenseManagement.Models;

namespace ExpenseManagement.Services;

public interface IDummyDataService
{
    IEnumerable<Expense> GetDummyExpenses();
    IEnumerable<User> GetDummyUsers();
    IEnumerable<ExpenseCategory> GetDummyCategories();
    IEnumerable<ExpenseStatus> GetDummyStatuses();
    Expense? GetDummyExpenseById(int id);
}
