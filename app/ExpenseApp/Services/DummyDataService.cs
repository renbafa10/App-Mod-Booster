using ExpenseApp.Models;

namespace ExpenseApp.Services;

/// <summary>Generates realistic dummy data used as fallback when the database is unavailable.</summary>
public class DummyDataService
{
    public List<Expense> GetDummyExpenses()
    {
        return new List<Expense>
        {
            new Expense
            {
                ExpenseId   = 1,
                UserId      = 1,
                UserName    = "Alice Example",
                CategoryId  = 1,
                CategoryName = "Travel",
                StatusId    = 2,
                StatusName  = "Submitted",
                AmountMinor = 2540,
                Currency    = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-14),
                Description = "Taxi from airport to client site",
                SubmittedAt = DateTime.UtcNow.AddDays(-13),
                CreatedAt   = DateTime.UtcNow.AddDays(-14)
            },
            new Expense
            {
                ExpenseId   = 2,
                UserId      = 1,
                UserName    = "Alice Example",
                CategoryId  = 2,
                CategoryName = "Meals",
                StatusId    = 3,
                StatusName  = "Approved",
                AmountMinor = 1425,
                Currency    = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-30),
                Description = "Client lunch meeting",
                SubmittedAt = DateTime.UtcNow.AddDays(-29),
                ReviewedBy  = 2,
                ReviewedByName = "Bob Manager",
                ReviewedAt  = DateTime.UtcNow.AddDays(-28),
                CreatedAt   = DateTime.UtcNow.AddDays(-30)
            },
            new Expense
            {
                ExpenseId   = 3,
                UserId      = 1,
                UserName    = "Alice Example",
                CategoryId  = 3,
                CategoryName = "Supplies",
                StatusId    = 1,
                StatusName  = "Draft",
                AmountMinor = 799,
                Currency    = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-3),
                Description = "Office stationery",
                CreatedAt   = DateTime.UtcNow.AddDays(-3)
            },
            new Expense
            {
                ExpenseId   = 4,
                UserId      = 1,
                UserName    = "Alice Example",
                CategoryId  = 4,
                CategoryName = "Accommodation",
                StatusId    = 3,
                StatusName  = "Approved",
                AmountMinor = 12300,
                Currency    = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-60),
                Description = "Hotel during client visit",
                SubmittedAt = DateTime.UtcNow.AddDays(-59),
                ReviewedBy  = 2,
                ReviewedByName = "Bob Manager",
                ReviewedAt  = DateTime.UtcNow.AddDays(-58),
                CreatedAt   = DateTime.UtcNow.AddDays(-60)
            },
            new Expense
            {
                ExpenseId   = 5,
                UserId      = 1,
                UserName    = "Alice Example",
                CategoryId  = 5,
                CategoryName = "Other",
                StatusId    = 4,
                StatusName  = "Rejected",
                AmountMinor = 5000,
                Currency    = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-45),
                Description = "Conference registration fee (personal)",
                SubmittedAt = DateTime.UtcNow.AddDays(-44),
                ReviewedBy  = 2,
                ReviewedByName = "Bob Manager",
                ReviewedAt  = DateTime.UtcNow.AddDays(-43),
                CreatedAt   = DateTime.UtcNow.AddDays(-45)
            },
            new Expense
            {
                ExpenseId   = 6,
                UserId      = 1,
                UserName    = "Alice Example",
                CategoryId  = 1,
                CategoryName = "Travel",
                StatusId    = 2,
                StatusName  = "Submitted",
                AmountMinor = 8750,
                Currency    = "GBP",
                ExpenseDate = DateTime.UtcNow.AddDays(-7),
                Description = "Train to London HQ",
                SubmittedAt = DateTime.UtcNow.AddDays(-6),
                CreatedAt   = DateTime.UtcNow.AddDays(-7)
            }
        };
    }

    public List<Expense> GetDummyPendingExpenses()
        => GetDummyExpenses().Where(e => e.StatusName == "Submitted").ToList();

    public List<Category> GetDummyCategories()
    {
        return new List<Category>
        {
            new Category { CategoryId = 1, CategoryName = "Travel",        IsActive = true },
            new Category { CategoryId = 2, CategoryName = "Meals",         IsActive = true },
            new Category { CategoryId = 3, CategoryName = "Supplies",      IsActive = true },
            new Category { CategoryId = 4, CategoryName = "Accommodation", IsActive = true },
            new Category { CategoryId = 5, CategoryName = "Other",         IsActive = true }
        };
    }

    public List<User> GetDummyUsers()
    {
        return new List<User>
        {
            new User { UserId = 1, UserName = "Alice Example", Email = "alice@example.co.uk",      RoleId = 1, RoleName = "Employee", ManagerId = 2, IsActive = true },
            new User { UserId = 2, UserName = "Bob Manager",   Email = "bob.manager@example.co.uk", RoleId = 2, RoleName = "Manager",  ManagerId = null, IsActive = true }
        };
    }

    public List<ExpenseStatus> GetDummyStatuses()
    {
        return new List<ExpenseStatus>
        {
            new ExpenseStatus { StatusId = 1, StatusName = "Draft" },
            new ExpenseStatus { StatusId = 2, StatusName = "Submitted" },
            new ExpenseStatus { StatusId = 3, StatusName = "Approved" },
            new ExpenseStatus { StatusId = 4, StatusName = "Rejected" }
        };
    }
}
