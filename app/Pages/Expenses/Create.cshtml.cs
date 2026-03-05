using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using ExpenseManagement.Models;
using ExpenseManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ExpenseManagement.Pages.Expenses;

public class CreateModel : PageModel
{
    private readonly IExpenseService _expenseService;
    private readonly IDummyDataService _dummyDataService;

    public CreateModel(IExpenseService expenseService, IDummyDataService dummyDataService)
    {
        _expenseService = expenseService;
        _dummyDataService = dummyDataService;
    }

    [BindProperty]
    public CreateInputModel Input { get; set; } = new();

    public SelectList UserSelectList { get; set; } = new SelectList(Enumerable.Empty<object>());
    public SelectList CategorySelectList { get; set; } = new SelectList(Enumerable.Empty<object>());
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        await LoadSelectListsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadSelectListsAsync();
            return Page();
        }

        var request = new CreateExpenseRequest
        {
            UserId = Input.UserId,
            CategoryId = Input.CategoryId,
            AmountMinor = Input.AmountMinor,
            Currency = "GBP",
            ExpenseDate = Input.ExpenseDate,
            Description = Input.Description,
            ReceiptFile = Input.ReceiptFile
        };

        var (success, error) = await _expenseService.CreateExpenseAsync(request);
        if (!success)
        {
            ErrorMessage = BuildErrorMessage(error!);
            await LoadSelectListsAsync();
            ModelState.AddModelError(string.Empty, "Unable to save expense — database unavailable. Please try again later.");
            return Page();
        }

        TempData["SuccessMessage"] = "Expense submitted successfully.";
        return RedirectToPage("/Index");
    }

    private async Task LoadSelectListsAsync()
    {
        var (users, userErr) = await _expenseService.GetUsersAsync();
        var userList = userErr == null ? users : _dummyDataService.GetDummyUsers();
        if (userErr != null) ErrorMessage ??= BuildErrorMessage(userErr);

        var (categories, catErr) = await _expenseService.GetExpenseCategoriesAsync();
        var catList = catErr == null ? categories : _dummyDataService.GetDummyCategories();
        if (catErr != null) ErrorMessage ??= BuildErrorMessage(catErr);

        UserSelectList = new SelectList(userList, "UserId", "UserName");
        CategorySelectList = new SelectList(catList, "CategoryId", "CategoryName");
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

public class CreateInputModel
{
    [Required]
    public int UserId { get; set; }

    [Required]
    public int CategoryId { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    public int AmountMinor { get; set; }

    [Required]
    public DateTime ExpenseDate { get; set; } = DateTime.Today;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(500)]
    public string? ReceiptFile { get; set; }
}
