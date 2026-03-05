using ExpenseManagement.Models;

namespace ExpenseManagement.Services;

public class DummyDataService : IDummyDataService
{
    private static readonly List<ExpenseCategory> _categories = new()
    {
        new() { CategoryId = 1, CategoryName = "Travel", IsActive = true },
        new() { CategoryId = 2, CategoryName = "Meals", IsActive = true },
        new() { CategoryId = 3, CategoryName = "Supplies", IsActive = true },
        new() { CategoryId = 4, CategoryName = "Accommodation", IsActive = true },
        new() { CategoryId = 5, CategoryName = "Other", IsActive = true }
    };

    private static readonly List<ExpenseStatus> _statuses = new()
    {
        new() { StatusId = 1, StatusName = "Draft" },
        new() { StatusId = 2, StatusName = "Submitted" },
        new() { StatusId = 3, StatusName = "Approved" },
        new() { StatusId = 4, StatusName = "Rejected" }
    };

    private static readonly List<User> _users = new()
    {
        new()
        {
            UserId = 1, UserName = "Alice Example", Email = "alice@example.co.uk",
            RoleId = 1, RoleName = "Employee", ManagerId = 2, ManagerName = "Bob Manager",
            IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-180)
        },
        new()
        {
            UserId = 2, UserName = "Bob Manager", Email = "bob.manager@example.co.uk",
            RoleId = 2, RoleName = "Manager", ManagerId = null, ManagerName = null,
            IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-365)
        }
    };

    public IEnumerable<Expense> GetDummyExpenses()
    {
        return new List<Expense>
        {
            new()
            {
                ExpenseId = 1, UserId = 1, UserName = "Alice Example", UserEmail = "alice@example.co.uk",
                CategoryId = 1, CategoryName = "Travel",
                StatusId = 2, StatusName = "Submitted",
                AmountMinor = 2540, Currency = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-14),
                Description = "Taxi from airport to client site",
                ReceiptFile = "/receipts/alice/taxi.jpg",
                SubmittedAt = DateTime.UtcNow.AddDays(-13),
                CreatedAt = DateTime.UtcNow.AddDays(-14)
            },
            new()
            {
                ExpenseId = 2, UserId = 1, UserName = "Alice Example", UserEmail = "alice@example.co.uk",
                CategoryId = 2, CategoryName = "Meals",
                StatusId = 3, StatusName = "Approved",
                AmountMinor = 1425, Currency = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-50),
                Description = "Client lunch meeting",
                ReceiptFile = "/receipts/alice/lunch.jpg",
                SubmittedAt = DateTime.UtcNow.AddDays(-49),
                ReviewedBy = 2, ReviewedByName = "Bob Manager",
                ReviewedAt = DateTime.UtcNow.AddDays(-48),
                CreatedAt = DateTime.UtcNow.AddDays(-50)
            },
            new()
            {
                ExpenseId = 3, UserId = 1, UserName = "Alice Example", UserEmail = "alice@example.co.uk",
                CategoryId = 3, CategoryName = "Supplies",
                StatusId = 1, StatusName = "Draft",
                AmountMinor = 799, Currency = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-3),
                Description = "Office stationery",
                ReceiptFile = null,
                SubmittedAt = null,
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            },
            new()
            {
                ExpenseId = 4, UserId = 1, UserName = "Alice Example", UserEmail = "alice@example.co.uk",
                CategoryId = 4, CategoryName = "Accommodation",
                StatusId = 3, StatusName = "Approved",
                AmountMinor = 12300, Currency = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-80),
                Description = "Hotel during client visit",
                ReceiptFile = "/receipts/alice/hotel.jpg",
                SubmittedAt = DateTime.UtcNow.AddDays(-79),
                ReviewedBy = 2, ReviewedByName = "Bob Manager",
                ReviewedAt = DateTime.UtcNow.AddDays(-77),
                CreatedAt = DateTime.UtcNow.AddDays(-80)
            },
            new()
            {
                ExpenseId = 5, UserId = 1, UserName = "Alice Example", UserEmail = "alice@example.co.uk",
                CategoryId = 1, CategoryName = "Travel",
                StatusId = 4, StatusName = "Rejected",
                AmountMinor = 8500, Currency = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-30),
                Description = "Train tickets - missing receipt",
                ReceiptFile = null,
                SubmittedAt = DateTime.UtcNow.AddDays(-29),
                ReviewedBy = 2, ReviewedByName = "Bob Manager",
                ReviewedAt = DateTime.UtcNow.AddDays(-28),
                CreatedAt = DateTime.UtcNow.AddDays(-30)
            }
        };
    }

    public IEnumerable<User> GetDummyUsers() => _users;

    public IEnumerable<ExpenseCategory> GetDummyCategories() => _categories;

    public IEnumerable<ExpenseStatus> GetDummyStatuses() => _statuses;

    public Expense? GetDummyExpenseById(int id) =>
        GetDummyExpenses().FirstOrDefault(e => e.ExpenseId == id);
}
