using System.Data;
using Microsoft.Data.SqlClient;
using ExpenseManagement.Models;

namespace ExpenseManagement.Services;

public class ExpenseService : IExpenseService
{
    private readonly string _connectionString;
    private readonly ILogger<ExpenseService> _logger;

    public ExpenseService(IConfiguration configuration, ILogger<ExpenseService> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        _logger = logger;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<(IEnumerable<Expense> Expenses, Exception? Error)> GetAllExpensesAsync()
    {
        try
        {
            var expenses = new List<Expense>();
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_GetAllExpenses", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                expenses.Add(MapExpense(reader));
            return (expenses, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get all expenses");
            return (Enumerable.Empty<Expense>(), ex);
        }
    }

    public async Task<(IEnumerable<Expense> Expenses, Exception? Error)> GetExpensesByUserAsync(int userId)
    {
        try
        {
            var expenses = new List<Expense>();
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_GetExpensesByUser", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@UserId", userId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                expenses.Add(MapExpense(reader));
            return (expenses, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get expenses for user {UserId}", userId);
            return (Enumerable.Empty<Expense>(), ex);
        }
    }

    public async Task<(IEnumerable<Expense> Expenses, Exception? Error)> GetExpensesByStatusAsync(int statusId)
    {
        try
        {
            var expenses = new List<Expense>();
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_GetExpensesByStatus", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@StatusId", statusId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                expenses.Add(MapExpense(reader));
            return (expenses, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get expenses by status {StatusId}", statusId);
            return (Enumerable.Empty<Expense>(), ex);
        }
    }

    public async Task<(Expense? Expense, Exception? Error)> GetExpenseByIdAsync(int expenseId)
    {
        try
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_GetExpenseById", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@ExpenseId", expenseId);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return (MapExpense(reader), null);
            return (null, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get expense {ExpenseId}", expenseId);
            return (null, ex);
        }
    }

    public async Task<(bool Success, Exception? Error)> CreateExpenseAsync(CreateExpenseRequest request)
    {
        try
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_CreateExpense", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@UserId", request.UserId);
            cmd.Parameters.AddWithValue("@CategoryId", request.CategoryId);
            cmd.Parameters.AddWithValue("@AmountMinor", request.AmountMinor);
            cmd.Parameters.AddWithValue("@Currency", request.Currency);
            cmd.Parameters.AddWithValue("@ExpenseDate", request.ExpenseDate);
            cmd.Parameters.AddWithValue("@Description", (object?)request.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ReceiptFile", (object?)request.ReceiptFile ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create expense");
            return (false, ex);
        }
    }

    public async Task<(bool Success, Exception? Error)> UpdateExpenseStatusAsync(UpdateExpenseStatusRequest request)
    {
        try
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_UpdateExpenseStatus", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@ExpenseId", request.ExpenseId);
            cmd.Parameters.AddWithValue("@StatusId", request.StatusId);
            cmd.Parameters.AddWithValue("@ReviewedBy", (object?)request.ReviewedBy ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update expense status for expense {ExpenseId}", request.ExpenseId);
            return (false, ex);
        }
    }

    public async Task<(IEnumerable<User> Users, Exception? Error)> GetUsersAsync()
    {
        try
        {
            var users = new List<User>();
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_GetUsers", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                users.Add(new User
                {
                    UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                    UserName = reader.GetString(reader.GetOrdinal("UserName")),
                    Email = reader.GetString(reader.GetOrdinal("Email")),
                    RoleId = reader.GetInt32(reader.GetOrdinal("RoleId")),
                    RoleName = reader.GetString(reader.GetOrdinal("RoleName")),
                    ManagerId = reader.IsDBNull(reader.GetOrdinal("ManagerId")) ? null : reader.GetInt32(reader.GetOrdinal("ManagerId")),
                    ManagerName = reader.IsDBNull(reader.GetOrdinal("ManagerName")) ? null : reader.GetString(reader.GetOrdinal("ManagerName")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                });
            }
            return (users, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get users");
            return (Enumerable.Empty<User>(), ex);
        }
    }

    public async Task<(IEnumerable<ExpenseCategory> Categories, Exception? Error)> GetExpenseCategoriesAsync()
    {
        try
        {
            var categories = new List<ExpenseCategory>();
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_GetExpenseCategories", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                categories.Add(new ExpenseCategory
                {
                    CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                    CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                });
            }
            return (categories, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get expense categories");
            return (Enumerable.Empty<ExpenseCategory>(), ex);
        }
    }

    public async Task<(IEnumerable<ExpenseStatus> Statuses, Exception? Error)> GetExpenseStatusesAsync()
    {
        try
        {
            var statuses = new List<ExpenseStatus>();
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_GetExpenseStatuses", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                statuses.Add(new ExpenseStatus
                {
                    StatusId = reader.GetInt32(reader.GetOrdinal("StatusId")),
                    StatusName = reader.GetString(reader.GetOrdinal("StatusName"))
                });
            }
            return (statuses, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get expense statuses");
            return (Enumerable.Empty<ExpenseStatus>(), ex);
        }
    }

    public async Task<(IEnumerable<Expense> Expenses, Exception? Error)> GetPendingExpensesForManagerAsync(int managerId)
    {
        try
        {
            var expenses = new List<Expense>();
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("usp_GetPendingExpensesForManager", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@ManagerId", managerId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                expenses.Add(MapExpense(reader));
            return (expenses, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get pending expenses for manager {ManagerId}", managerId);
            return (Enumerable.Empty<Expense>(), ex);
        }
    }

    private static Expense MapExpense(SqlDataReader reader) => new()
    {
        ExpenseId = reader.GetInt32(reader.GetOrdinal("ExpenseId")),
        UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
        UserName = reader.GetString(reader.GetOrdinal("UserName")),
        UserEmail = reader.GetString(reader.GetOrdinal("UserEmail")),
        CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
        CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
        StatusId = reader.GetInt32(reader.GetOrdinal("StatusId")),
        StatusName = reader.GetString(reader.GetOrdinal("StatusName")),
        AmountMinor = reader.GetInt32(reader.GetOrdinal("AmountMinor")),
        Currency = reader.GetString(reader.GetOrdinal("Currency")),
        ExpenseDate = reader.GetDateTime(reader.GetOrdinal("ExpenseDate")),
        Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
        ReceiptFile = reader.IsDBNull(reader.GetOrdinal("ReceiptFile")) ? null : reader.GetString(reader.GetOrdinal("ReceiptFile")),
        SubmittedAt = reader.IsDBNull(reader.GetOrdinal("SubmittedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("SubmittedAt")),
        ReviewedBy = reader.IsDBNull(reader.GetOrdinal("ReviewedBy")) ? null : reader.GetInt32(reader.GetOrdinal("ReviewedBy")),
        ReviewedByName = reader.IsDBNull(reader.GetOrdinal("ReviewedByName")) ? null : reader.GetString(reader.GetOrdinal("ReviewedByName")),
        ReviewedAt = reader.IsDBNull(reader.GetOrdinal("ReviewedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("ReviewedAt")),
        CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
    };
}
