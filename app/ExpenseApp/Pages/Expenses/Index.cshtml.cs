using ExpenseApp.Models;
using ExpenseApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseApp.Pages.Expenses;

public class IndexModel : PageModel
{
    private readonly IExpenseService _expenseService;

    public List<Expense> Expenses { get; private set; } = new();
    public string? ErrorMessage { get; private set; }

    public IndexModel(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    public async Task OnGetAsync()
    {
        Expenses     = await _expenseService.GetAllExpensesAsync();
        ErrorMessage = _expenseService.LastErrorMessage;
    }

    public async Task<IActionResult> OnPostSubmitAsync(int expenseId)
    {
        await _expenseService.SubmitExpenseAsync(expenseId);
        return RedirectToPage();
    }
}
