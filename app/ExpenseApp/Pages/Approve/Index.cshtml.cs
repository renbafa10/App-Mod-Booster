using ExpenseApp.Models;
using ExpenseApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseApp.Pages.Approve;

public class IndexModel : PageModel
{
    private readonly IExpenseService _expenseService;

    public List<Expense> PendingExpenses { get; private set; } = new();
    public string? ErrorMessage { get; private set; }

    // Default manager ID – in a real app this would come from the authenticated user
    public int ManagerId { get; private set; } = 2;

    public IndexModel(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    public async Task OnGetAsync()
    {
        PendingExpenses = await _expenseService.GetPendingExpensesAsync();
        ErrorMessage    = _expenseService.LastErrorMessage;
    }

    public async Task<IActionResult> OnPostApproveAsync(int expenseId, int reviewedBy)
    {
        await _expenseService.ApproveExpenseAsync(expenseId, reviewedBy);
        TempData["SuccessMessage"] = $"Expense #{expenseId} has been approved.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(int expenseId, int reviewedBy)
    {
        await _expenseService.RejectExpenseAsync(expenseId, reviewedBy);
        TempData["SuccessMessage"] = $"Expense #{expenseId} has been rejected.";
        return RedirectToPage();
    }
}
