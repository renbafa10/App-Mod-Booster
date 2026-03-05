using System.Runtime.CompilerServices;
using ExpenseManagement.Models;
using ExpenseManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseManagement.Pages;

public class IndexModel : PageModel
{
    private readonly IExpenseService _expenseService;
    private readonly IDummyDataService _dummyDataService;

    public IndexModel(IExpenseService expenseService, IDummyDataService dummyDataService)
    {
        _expenseService = expenseService;
        _dummyDataService = dummyDataService;
    }

    public IEnumerable<Expense> Expenses { get; set; } = Enumerable.Empty<Expense>();
    public IEnumerable<User> Users { get; set; } = Enumerable.Empty<User>();
    public IEnumerable<ExpenseStatus> Statuses { get; set; } = Enumerable.Empty<ExpenseStatus>();
    public ExpenseFilter Filter { get; set; } = new();
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(
        int? statusId,
        int? userId,
        DateTime? dateFrom,
        DateTime? dateTo)
    {
        Filter = new ExpenseFilter
        {
            StatusId = statusId,
            UserId = userId,
            DateFrom = dateFrom,
            DateTo = dateTo
        };

        Exception? dbError = null;

        var (statuses, statusErr) = await _expenseService.GetExpenseStatusesAsync();
        dbError ??= statusErr;
        Statuses = statusErr == null ? statuses : _dummyDataService.GetDummyStatuses();

        var (users, userErr) = await _expenseService.GetUsersAsync();
        dbError ??= userErr;
        Users = userErr == null ? users : _dummyDataService.GetDummyUsers();

        IEnumerable<Expense> allExpenses;

        if (statusId.HasValue)
        {
            var (expenses, err) = await _expenseService.GetExpensesByStatusAsync(statusId.Value);
            dbError ??= err;
            allExpenses = err == null ? expenses : _dummyDataService.GetDummyExpenses().Where(e => e.StatusId == statusId.Value);
        }
        else if (userId.HasValue)
        {
            var (expenses, err) = await _expenseService.GetExpensesByUserAsync(userId.Value);
            dbError ??= err;
            allExpenses = err == null ? expenses : _dummyDataService.GetDummyExpenses().Where(e => e.UserId == userId.Value);
        }
        else
        {
            var (expenses, err) = await _expenseService.GetAllExpensesAsync();
            dbError ??= err;
            allExpenses = err == null ? expenses : _dummyDataService.GetDummyExpenses();
        }

        if (dateFrom.HasValue)
            allExpenses = allExpenses.Where(e => e.ExpenseDate >= dateFrom.Value);
        if (dateTo.HasValue)
            allExpenses = allExpenses.Where(e => e.ExpenseDate <= dateTo.Value);

        Expenses = allExpenses.OrderByDescending(e => e.CreatedAt);

        if (dbError != null)
            ErrorMessage = BuildErrorMessage(dbError);
    }

    private static string BuildErrorMessage(Exception ex, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var fileName = Path.GetFileName(file);
        return $"[{fileName}:{line}] {ex.GetType().Name}: {ex.Message}\n\n" +
               $"This may indicate a Managed Identity configuration issue. Ensure:\n" +
               $"  • The Managed Identity is assigned to the App Service\n" +
               $"  • The connection string includes Authentication=Active Directory Managed Identity\n" +
               $"  • User Id=<client-id> is set to the Managed Identity's client ID\n" +
               $"  • The SQL user has been created via script.sql and granted execute permissions";
    }
}
