using System.Runtime.CompilerServices;
using ExpenseManagement.Models;
using ExpenseManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ExpenseManagement.Pages.Expenses;

public class ReviewModel : PageModel
{
    private readonly IExpenseService _expenseService;
    private readonly IDummyDataService _dummyDataService;

    // StatusId constants matching the database seed data
    private const int StatusSubmitted = 2;
    private const int StatusApproved = 3;
    private const int StatusRejected = 4;

    public ReviewModel(IExpenseService expenseService, IDummyDataService dummyDataService)
    {
        _expenseService = expenseService;
        _dummyDataService = dummyDataService;
    }

    public Expense? Expense { get; set; }
    public SelectList ManagerSelectList { get; set; } = new SelectList(Enumerable.Empty<object>());
    public string? ErrorMessage { get; set; }

    [BindProperty]
    public int ExpenseId { get; set; }

    [BindProperty]
    public int? ReviewerId { get; set; }

    public async Task OnGetAsync(int id)
    {
        ExpenseId = id;
        await LoadDataAsync(id);
    }

    public async Task<IActionResult> OnPostApproveAsync()
    {
        return await ProcessReviewAsync(StatusApproved, "approved");
    }

    public async Task<IActionResult> OnPostRejectAsync()
    {
        return await ProcessReviewAsync(StatusRejected, "rejected");
    }

    private async Task<IActionResult> ProcessReviewAsync(int newStatusId, string action)
    {
        var request = new UpdateExpenseStatusRequest
        {
            ExpenseId = ExpenseId,
            StatusId = newStatusId,
            ReviewedBy = ReviewerId
        };

        var (success, error) = await _expenseService.UpdateExpenseStatusAsync(request);
        if (!success)
        {
            ErrorMessage = BuildErrorMessage(error!);
            await LoadDataAsync(ExpenseId);
            ModelState.AddModelError(string.Empty, "Unable to update expense — database unavailable.");
            return Page();
        }

        TempData["SuccessMessage"] = $"Expense #{ExpenseId} has been {action} successfully.";
        return RedirectToPage("/Index");
    }

    private async Task LoadDataAsync(int expenseId)
    {
        var (expense, expError) = await _expenseService.GetExpenseByIdAsync(expenseId);
        if (expError != null)
        {
            ErrorMessage = BuildErrorMessage(expError);
            Expense = _dummyDataService.GetDummyExpenseById(expenseId);
        }
        else
        {
            Expense = expense;
        }

        var (users, userErr) = await _expenseService.GetUsersAsync();
        if (userErr != null) ErrorMessage ??= BuildErrorMessage(userErr);
        var managers = (userErr == null ? users : _dummyDataService.GetDummyUsers())
            .Where(u => u.RoleName == "Manager");
        ManagerSelectList = new SelectList(managers, "UserId", "UserName");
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
