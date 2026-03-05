using ExpenseApp.Models;
using ExpenseApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseApp.Controllers;

[ApiController]
[Route("api/users")]
[Produces("application/json")]
public class UsersApiController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public UsersApiController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    /// <summary>Get all active users.</summary>
    [HttpGet]
    public async Task<ActionResult<List<User>>> GetAll()
    {
        var users = await _expenseService.GetUsersAsync();
        return Ok(users);
    }

    /// <summary>Get a specific user by ID.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<User>> GetById(int id)
    {
        var user = await _expenseService.GetUserByIdAsync(id);
        if (user == null) return NotFound();
        return Ok(user);
    }
}
