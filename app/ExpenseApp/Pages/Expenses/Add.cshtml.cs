using ExpenseApp.Models;
using ExpenseApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ExpenseApp.Pages.Expenses;

public class AddModel : PageModel
{
    private readonly IExpenseService _expenseService;

    [BindProperty]
    public new CreateExpenseRequest Request { get; set; } = new();

    public List<Category> Categories { get; private set; } = new();
    public List<User> Users { get; private set; } = new();
    public string? ErrorMessage { get; private set; }

    public AddModel(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    public async Task OnGetAsync()
    {
        Categories   = await _expenseService.GetCategoriesAsync();
        Users        = await _expenseService.GetUsersAsync();
        ErrorMessage = _expenseService.LastErrorMessage;

        // Default date to today
        Request.ExpenseDate = DateTime.Today;
        Request.Currency    = "GBP";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Categories = await _expenseService.GetCategoriesAsync();
        Users      = await _expenseService.GetUsersAsync();

        if (!ModelState.IsValid)
        {
            ErrorMessage = _expenseService.LastErrorMessage;
            return Page();
        }

        Request.Currency = "GBP";
        var newId = await _expenseService.CreateExpenseAsync(Request);
        ErrorMessage = _expenseService.LastErrorMessage;

        if (newId > 0)
        {
            TempData["SuccessMessage"] = $"Expense #{newId} saved as Draft.";
            return RedirectToPage("/Expenses/Index");
        }

        ModelState.AddModelError(string.Empty, "Failed to save expense. Please try again.");
        return Page();
    }
}
