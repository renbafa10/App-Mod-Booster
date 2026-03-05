using ExpenseApp.Models;
using ExpenseApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseApp.Controllers;

[ApiController]
[Route("api/categories")]
[Produces("application/json")]
public class CategoriesApiController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public CategoriesApiController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    /// <summary>Get all active expense categories.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Category>>> GetAll()
    {
        var categories = await _expenseService.GetCategoriesAsync();
        return Ok(categories);
    }
}
