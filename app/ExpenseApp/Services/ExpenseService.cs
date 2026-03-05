using System.Diagnostics;
using ExpenseApp.Data;
using ExpenseApp.Models;
using Microsoft.Data.SqlClient;

namespace ExpenseApp.Services;

public class ExpenseService : IExpenseService
{
    private readonly DatabaseContext _dbContext;
    private readonly DummyDataService _dummyData;
    private readonly ILogger<ExpenseService> _logger;

    // Thread-safe storage for last error message
    private static string? _lastErrorMessage;
    private static readonly object _errorLock = new object();

    public string? LastErrorMessage
    {
        get { lock (_errorLock) { return _lastErrorMessage; } }
    }

    private void SetError(Exception ex)
    {
        var st = new StackTrace(ex, true);
        var frame = st.GetFrame(0);
        var file = frame?.GetFileName() ?? "unknown";
        var line = frame?.GetFileLineNumber() ?? 0;
        var msg = $"{ex.GetType().Name}: {ex.Message} [at {System.IO.Path.GetFileName(file)}:{line}]";
        lock (_errorLock) { _lastErrorMessage = msg; }
        _logger.LogError(ex, "Database operation failed: {Message}", msg);
    }

    private void ClearError()
    {
        lock (_errorLock) { _lastErrorMessage = null; }
    }

    public ExpenseService(DatabaseContext dbContext, DummyDataService dummyData, ILogger<ExpenseService> logger)
    {
        _dbContext = dbContext;
        _dummyData = dummyData;
        _logger    = logger;
    }

    public async Task<List<Expense>> GetAllExpensesAsync()
    {
        try
        {
            var results = new List<Expense>();
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_GetAllExpenses", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                results.Add(MapExpense(reader));
            ClearError();
            return results;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return _dummyData.GetDummyExpenses();
        }
    }

    public async Task<List<Expense>> GetExpensesByUserAsync(int userId)
    {
        try
        {
            var results = new List<Expense>();
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_GetExpensesByUser", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@UserId", userId);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                results.Add(MapExpense(reader));
            ClearError();
            return results;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return _dummyData.GetDummyExpenses().Where(e => e.UserId == userId).ToList();
        }
    }

    public async Task<List<Expense>> GetPendingExpensesAsync()
    {
        try
        {
            var results = new List<Expense>();
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_GetPendingExpenses", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                results.Add(MapExpense(reader));
            ClearError();
            return results;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return _dummyData.GetDummyPendingExpenses();
        }
    }

    public async Task<Expense?> GetExpenseByIdAsync(int expenseId)
    {
        try
        {
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_GetExpenseById", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@ExpenseId", expenseId);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                ClearError();
                return MapExpense(reader);
            }
            ClearError();
            return null;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return _dummyData.GetDummyExpenses().FirstOrDefault(e => e.ExpenseId == expenseId);
        }
    }

    public async Task<int> CreateExpenseAsync(CreateExpenseRequest request)
    {
        try
        {
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_CreateExpense", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@UserId",      request.UserId);
            cmd.Parameters.AddWithValue("@CategoryId",  request.CategoryId);
            cmd.Parameters.AddWithValue("@AmountMinor", request.AmountMinor);
            cmd.Parameters.AddWithValue("@Currency",    request.Currency);
            cmd.Parameters.AddWithValue("@ExpenseDate", request.ExpenseDate.Date);
            cmd.Parameters.AddWithValue("@Description", (object?)request.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ReceiptFile", DBNull.Value);
            var result = await cmd.ExecuteScalarAsync();
            ClearError();
            return Convert.ToInt32(result);
        }
        catch (Exception ex)
        {
            SetError(ex);
            return 0;
        }
    }

    public async Task<bool> SubmitExpenseAsync(int expenseId)
    {
        try
        {
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_SubmitExpense", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@ExpenseId", expenseId);
            await cmd.ExecuteNonQueryAsync();
            ClearError();
            return true;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return false;
        }
    }

    public async Task<bool> ApproveExpenseAsync(int expenseId, int reviewedBy)
    {
        try
        {
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_ApproveExpense", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@ExpenseId",  expenseId);
            cmd.Parameters.AddWithValue("@ReviewedBy", reviewedBy);
            await cmd.ExecuteNonQueryAsync();
            ClearError();
            return true;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return false;
        }
    }

    public async Task<bool> RejectExpenseAsync(int expenseId, int reviewedBy)
    {
        try
        {
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_RejectExpense", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@ExpenseId",  expenseId);
            cmd.Parameters.AddWithValue("@ReviewedBy", reviewedBy);
            await cmd.ExecuteNonQueryAsync();
            ClearError();
            return true;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return false;
        }
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        try
        {
            var results = new List<Category>();
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_GetCategories", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new Category
                {
                    CategoryId   = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                    CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                    IsActive     = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                });
            }
            ClearError();
            return results;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return _dummyData.GetDummyCategories();
        }
    }

    public async Task<List<User>> GetUsersAsync()
    {
        try
        {
            var results = new List<User>();
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_GetUsers", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                results.Add(MapUser(reader));
            ClearError();
            return results;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return _dummyData.GetDummyUsers();
        }
    }

    public async Task<List<ExpenseStatus>> GetExpenseStatusesAsync()
    {
        try
        {
            var results = new List<ExpenseStatus>();
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_GetExpenseStatuses", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new ExpenseStatus
                {
                    StatusId   = reader.GetInt32(reader.GetOrdinal("StatusId")),
                    StatusName = reader.GetString(reader.GetOrdinal("StatusName"))
                });
            }
            ClearError();
            return results;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return _dummyData.GetDummyStatuses();
        }
    }

    public async Task<User?> GetUserByIdAsync(int userId)
    {
        try
        {
            using var conn = await _dbContext.GetConnectionAsync();
            using var cmd = new SqlCommand("dbo.usp_GetUserById", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@UserId", userId);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                ClearError();
                return MapUser(reader);
            }
            ClearError();
            return null;
        }
        catch (Exception ex)
        {
            SetError(ex);
            return _dummyData.GetDummyUsers().FirstOrDefault(u => u.UserId == userId);
        }
    }

    // ---- private helpers ----

    private static Expense MapExpense(SqlDataReader r)
    {
        int? reviewedBy = r.IsDBNull(r.GetOrdinal("ReviewedBy")) ? null : r.GetInt32(r.GetOrdinal("ReviewedBy"));
        return new Expense
        {
            ExpenseId      = r.GetInt32(r.GetOrdinal("ExpenseId")),
            UserId         = r.GetInt32(r.GetOrdinal("UserId")),
            UserName       = r.GetString(r.GetOrdinal("UserName")),
            CategoryId     = r.GetInt32(r.GetOrdinal("CategoryId")),
            CategoryName   = r.GetString(r.GetOrdinal("CategoryName")),
            StatusId       = r.GetInt32(r.GetOrdinal("StatusId")),
            StatusName     = r.GetString(r.GetOrdinal("StatusName")),
            AmountMinor    = r.GetInt32(r.GetOrdinal("AmountMinor")),
            Currency       = r.GetString(r.GetOrdinal("Currency")),
            ExpenseDate    = r.GetDateTime(r.GetOrdinal("ExpenseDate")),
            Description    = r.IsDBNull(r.GetOrdinal("Description"))   ? null : r.GetString(r.GetOrdinal("Description")),
            ReceiptFile    = r.IsDBNull(r.GetOrdinal("ReceiptFile"))    ? null : r.GetString(r.GetOrdinal("ReceiptFile")),
            SubmittedAt    = r.IsDBNull(r.GetOrdinal("SubmittedAt"))    ? null : r.GetDateTime(r.GetOrdinal("SubmittedAt")),
            ReviewedBy     = reviewedBy,
            ReviewedByName = r.IsDBNull(r.GetOrdinal("ReviewedByName")) ? null : r.GetString(r.GetOrdinal("ReviewedByName")),
            ReviewedAt     = r.IsDBNull(r.GetOrdinal("ReviewedAt"))     ? null : r.GetDateTime(r.GetOrdinal("ReviewedAt")),
            CreatedAt      = r.GetDateTime(r.GetOrdinal("CreatedAt"))
        };
    }

    private static User MapUser(SqlDataReader r)
    {
        return new User
        {
            UserId    = r.GetInt32(r.GetOrdinal("UserId")),
            UserName  = r.GetString(r.GetOrdinal("UserName")),
            Email     = r.GetString(r.GetOrdinal("Email")),
            RoleId    = r.GetInt32(r.GetOrdinal("RoleId")),
            RoleName  = r.GetString(r.GetOrdinal("RoleName")),
            ManagerId = r.IsDBNull(r.GetOrdinal("ManagerId")) ? null : r.GetInt32(r.GetOrdinal("ManagerId")),
            IsActive  = r.GetBoolean(r.GetOrdinal("IsActive"))
        };
    }
}
