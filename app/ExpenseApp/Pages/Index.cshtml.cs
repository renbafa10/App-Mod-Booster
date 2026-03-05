using ExpenseApp.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseApp.Pages;

public class IndexModel : PageModel
{
    private readonly IExpenseService _expenseService;

    public int DraftCount     { get; private set; }
    public int SubmittedCount { get; private set; }
    public int ApprovedCount  { get; private set; }
    public int RejectedCount  { get; private set; }
    public string? ErrorMessage { get; private set; }

    public IndexModel(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    public async Task OnGetAsync()
    {
        var expenses = await _expenseService.GetAllExpensesAsync();
        ErrorMessage  = _expenseService.LastErrorMessage;

        DraftCount     = expenses.Count(e => e.StatusName == "Draft");
        SubmittedCount = expenses.Count(e => e.StatusName == "Submitted");
        ApprovedCount  = expenses.Count(e => e.StatusName == "Approved");
        RejectedCount  = expenses.Count(e => e.StatusName == "Rejected");
    }
}
