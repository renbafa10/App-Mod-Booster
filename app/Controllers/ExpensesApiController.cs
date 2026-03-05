using Microsoft.AspNetCore.Mvc;
using ExpenseManagement.Models;
using ExpenseManagement.Services;

namespace ExpenseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ExpensesApiController : ControllerBase
{
    private readonly IExpenseService _expenseService;
    private readonly IDummyDataService _dummyDataService;

    public ExpensesApiController(IExpenseService expenseService, IDummyDataService dummyDataService)
    {
        _expenseService = expenseService;
        _dummyDataService = dummyDataService;
    }

    /// <summary>Gets all expenses.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Expense>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var (expenses, error) = await _expenseService.GetAllExpensesAsync();
        if (error != null)
            return Ok(_dummyDataService.GetDummyExpenses());
        return Ok(expenses);
    }

    /// <summary>Gets a single expense by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Expense), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var (expense, error) = await _expenseService.GetExpenseByIdAsync(id);
        if (error != null)
        {
            var dummy = _dummyDataService.GetDummyExpenseById(id);
            return dummy == null ? NotFound() : Ok(dummy);
        }
        return expense == null ? NotFound() : Ok(expense);
    }

    /// <summary>Gets expenses for a specific user.</summary>
    [HttpGet("user/{userId:int}")]
    [ProducesResponseType(typeof(IEnumerable<Expense>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByUser(int userId)
    {
        var (expenses, error) = await _expenseService.GetExpensesByUserAsync(userId);
        if (error != null)
            return Ok(_dummyDataService.GetDummyExpenses().Where(e => e.UserId == userId));
        return Ok(expenses);
    }

    /// <summary>Gets expenses filtered by status.</summary>
    [HttpGet("status/{statusId:int}")]
    [ProducesResponseType(typeof(IEnumerable<Expense>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByStatus(int statusId)
    {
        var (expenses, error) = await _expenseService.GetExpensesByStatusAsync(statusId);
        if (error != null)
            return Ok(_dummyDataService.GetDummyExpenses().Where(e => e.StatusId == statusId));
        return Ok(expenses);
    }

    /// <summary>Gets pending expenses for a manager to review.</summary>
    [HttpGet("pending/manager/{managerId:int}")]
    [ProducesResponseType(typeof(IEnumerable<Expense>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingForManager(int managerId)
    {
        var (expenses, error) = await _expenseService.GetPendingExpensesForManagerAsync(managerId);
        if (error != null)
            return Ok(_dummyDataService.GetDummyExpenses().Where(e => e.StatusId == 2));
        return Ok(expenses);
    }

    /// <summary>Creates a new expense.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Create([FromBody] CreateExpenseRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var (success, error) = await _expenseService.CreateExpenseAsync(request);
        if (!success)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Database unavailable", detail = error?.Message });

        return StatusCode(StatusCodes.Status201Created);
    }

    /// <summary>Updates the status of an expense (submit, approve, reject).</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateExpenseStatusRequest request)
    {
        if (request.ExpenseId != id)
            request.ExpenseId = id;

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var (success, error) = await _expenseService.UpdateExpenseStatusAsync(request);
        if (!success)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Database unavailable", detail = error?.Message });

        return NoContent();
    }

    /// <summary>Gets all users.</summary>
    [HttpGet("/api/users")]
    [ProducesResponseType(typeof(IEnumerable<User>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers()
    {
        var (users, error) = await _expenseService.GetUsersAsync();
        if (error != null)
            return Ok(_dummyDataService.GetDummyUsers());
        return Ok(users);
    }

    /// <summary>Gets all expense categories.</summary>
    [HttpGet("/api/categories")]
    [ProducesResponseType(typeof(IEnumerable<ExpenseCategory>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories()
    {
        var (categories, error) = await _expenseService.GetExpenseCategoriesAsync();
        if (error != null)
            return Ok(_dummyDataService.GetDummyCategories());
        return Ok(categories);
    }

    /// <summary>Gets all expense statuses.</summary>
    [HttpGet("/api/statuses")]
    [ProducesResponseType(typeof(IEnumerable<ExpenseStatus>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatuses()
    {
        var (statuses, error) = await _expenseService.GetExpenseStatusesAsync();
        if (error != null)
            return Ok(_dummyDataService.GetDummyStatuses());
        return Ok(statuses);
    }
}
