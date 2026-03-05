using ExpenseApp.Models;
using ExpenseApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseApp.Controllers;

[ApiController]
[Route("api/expenses")]
[Produces("application/json")]
public class ExpensesApiController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public ExpensesApiController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    /// <summary>Get all expenses.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Expense>>> GetAll()
    {
        var expenses = await _expenseService.GetAllExpensesAsync();
        return Ok(expenses);
    }

    /// <summary>Get pending (submitted) expenses for manager review.</summary>
    [HttpGet("pending")]
    public async Task<ActionResult<List<Expense>>> GetPending()
    {
        var expenses = await _expenseService.GetPendingExpensesAsync();
        return Ok(expenses);
    }

    /// <summary>Get a specific expense by ID.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Expense>> GetById(int id)
    {
        var expense = await _expenseService.GetExpenseByIdAsync(id);
        if (expense == null) return NotFound();
        return Ok(expense);
    }

    /// <summary>Create a new expense (Draft status).</summary>
    [HttpPost]
    public async Task<ActionResult<object>> Create([FromBody] CreateExpenseRequest request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var newId = await _expenseService.CreateExpenseAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = newId }, new { expenseId = newId });
    }

    /// <summary>Submit an expense for manager review.</summary>
    [HttpPut("{id:int}/submit")]
    public async Task<IActionResult> Submit(int id)
    {
        var success = await _expenseService.SubmitExpenseAsync(id);
        if (!success) return BadRequest("Failed to submit expense.");
        return NoContent();
    }

    /// <summary>Approve a submitted expense.</summary>
    [HttpPut("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, [FromQuery] int reviewedBy)
    {
        var success = await _expenseService.ApproveExpenseAsync(id, reviewedBy);
        if (!success) return BadRequest("Failed to approve expense.");
        return NoContent();
    }

    /// <summary>Reject a submitted expense.</summary>
    [HttpPut("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromQuery] int reviewedBy)
    {
        var success = await _expenseService.RejectExpenseAsync(id, reviewedBy);
        if (!success) return BadRequest("Failed to reject expense.");
        return NoContent();
    }
}
