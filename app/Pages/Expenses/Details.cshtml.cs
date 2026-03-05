using System.Runtime.CompilerServices;
using ExpenseManagement.Models;
using ExpenseManagement.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseManagement.Pages.Expenses;

public class DetailsModel : PageModel
{
    private readonly IExpenseService _expenseService;
    private readonly IDummyDataService _dummyDataService;

    public DetailsModel(IExpenseService expenseService, IDummyDataService dummyDataService)
    {
        _expenseService = expenseService;
        _dummyDataService = dummyDataService;
    }

    public Expense? Expense { get; set; }
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(int id)
    {
        var (expense, error) = await _expenseService.GetExpenseByIdAsync(id);

        if (error != null)
        {
            ErrorMessage = BuildErrorMessage(error);
            Expense = _dummyDataService.GetDummyExpenseById(id);
        }
        else
        {
            Expense = expense;
        }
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
