/*
  stored-procedures.sql
  Stored procedures for the Expense Management System
  Use CREATE OR ALTER PROCEDURE syntax for idempotent deployment
*/

SET NOCOUNT ON;
GO

-- ============================================================
-- usp_GetAllExpenses
-- Returns all expenses with joined user, category, status,
-- and reviewer information
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_GetAllExpenses
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        e.ExpenseId,
        e.UserId,
        u.UserName,
        u.Email         AS UserEmail,
        e.CategoryId,
        c.CategoryName,
        e.StatusId,
        s.StatusName,
        e.AmountMinor,
        e.Currency,
        e.ExpenseDate,
        e.Description,
        e.ReceiptFile,
        e.SubmittedAt,
        e.ReviewedBy,
        r.UserName      AS ReviewedByName,
        e.ReviewedAt,
        e.CreatedAt
    FROM dbo.Expenses e
    JOIN dbo.Users u               ON e.UserId     = u.UserId
    JOIN dbo.ExpenseCategories c   ON e.CategoryId = c.CategoryId
    JOIN dbo.ExpenseStatus s       ON e.StatusId   = s.StatusId
    LEFT JOIN dbo.Users r          ON e.ReviewedBy = r.UserId
    ORDER BY e.CreatedAt DESC;
END;
GO

-- ============================================================
-- usp_GetExpensesByUser
-- Returns all expenses submitted by a specific user
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_GetExpensesByUser
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        e.ExpenseId,
        e.UserId,
        u.UserName,
        u.Email         AS UserEmail,
        e.CategoryId,
        c.CategoryName,
        e.StatusId,
        s.StatusName,
        e.AmountMinor,
        e.Currency,
        e.ExpenseDate,
        e.Description,
        e.ReceiptFile,
        e.SubmittedAt,
        e.ReviewedBy,
        r.UserName      AS ReviewedByName,
        e.ReviewedAt,
        e.CreatedAt
    FROM dbo.Expenses e
    JOIN dbo.Users u               ON e.UserId     = u.UserId
    JOIN dbo.ExpenseCategories c   ON e.CategoryId = c.CategoryId
    JOIN dbo.ExpenseStatus s       ON e.StatusId   = s.StatusId
    LEFT JOIN dbo.Users r          ON e.ReviewedBy = r.UserId
    WHERE e.UserId = @UserId
    ORDER BY e.CreatedAt DESC;
END;
GO

-- ============================================================
-- usp_GetExpensesByStatus
-- Returns all expenses with a given status
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_GetExpensesByStatus
    @StatusId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        e.ExpenseId,
        e.UserId,
        u.UserName,
        u.Email         AS UserEmail,
        e.CategoryId,
        c.CategoryName,
        e.StatusId,
        s.StatusName,
        e.AmountMinor,
        e.Currency,
        e.ExpenseDate,
        e.Description,
        e.ReceiptFile,
        e.SubmittedAt,
        e.ReviewedBy,
        r.UserName      AS ReviewedByName,
        e.ReviewedAt,
        e.CreatedAt
    FROM dbo.Expenses e
    JOIN dbo.Users u               ON e.UserId     = u.UserId
    JOIN dbo.ExpenseCategories c   ON e.CategoryId = c.CategoryId
    JOIN dbo.ExpenseStatus s       ON e.StatusId   = s.StatusId
    LEFT JOIN dbo.Users r          ON e.ReviewedBy = r.UserId
    WHERE e.StatusId = @StatusId
    ORDER BY e.CreatedAt DESC;
END;
GO

-- ============================================================
-- usp_GetExpenseById
-- Returns a single expense by its primary key
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_GetExpenseById
    @ExpenseId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        e.ExpenseId,
        e.UserId,
        u.UserName,
        u.Email         AS UserEmail,
        e.CategoryId,
        c.CategoryName,
        e.StatusId,
        s.StatusName,
        e.AmountMinor,
        e.Currency,
        e.ExpenseDate,
        e.Description,
        e.ReceiptFile,
        e.SubmittedAt,
        e.ReviewedBy,
        r.UserName      AS ReviewedByName,
        e.ReviewedAt,
        e.CreatedAt
    FROM dbo.Expenses e
    JOIN dbo.Users u               ON e.UserId     = u.UserId
    JOIN dbo.ExpenseCategories c   ON e.CategoryId = c.CategoryId
    JOIN dbo.ExpenseStatus s       ON e.StatusId   = s.StatusId
    LEFT JOIN dbo.Users r          ON e.ReviewedBy = r.UserId
    WHERE e.ExpenseId = @ExpenseId;
END;
GO

-- ============================================================
-- usp_CreateExpense
-- Inserts a new expense record with Draft status
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_CreateExpense
    @UserId      INT,
    @CategoryId  INT,
    @AmountMinor INT,
    @Currency    NVARCHAR(3),
    @ExpenseDate DATE,
    @Description NVARCHAR(1000) = NULL,
    @ReceiptFile NVARCHAR(500)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @DraftStatusId INT;
    SELECT @DraftStatusId = StatusId FROM dbo.ExpenseStatus WHERE StatusName = 'Draft';

    INSERT INTO dbo.Expenses
        (UserId, CategoryId, StatusId, AmountMinor, Currency, ExpenseDate, Description, ReceiptFile, CreatedAt)
    VALUES
        (@UserId, @CategoryId, @DraftStatusId, @AmountMinor, @Currency, @ExpenseDate, @Description, @ReceiptFile, SYSUTCDATETIME());

    SELECT SCOPE_IDENTITY() AS NewExpenseId;
END;
GO

-- ============================================================
-- usp_UpdateExpenseStatus
-- Updates the status of an expense.
-- When transitioning to Submitted, sets SubmittedAt.
-- When transitioning to Approved or Rejected, sets ReviewedBy / ReviewedAt.
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_UpdateExpenseStatus
    @ExpenseId  INT,
    @StatusId   INT,
    @ReviewedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SubmittedStatusId INT, @ApprovedStatusId INT, @RejectedStatusId INT;

    SELECT @SubmittedStatusId = StatusId FROM dbo.ExpenseStatus WHERE StatusName = 'Submitted';
    SELECT @ApprovedStatusId  = StatusId FROM dbo.ExpenseStatus WHERE StatusName = 'Approved';
    SELECT @RejectedStatusId  = StatusId FROM dbo.ExpenseStatus WHERE StatusName = 'Rejected';

    UPDATE dbo.Expenses
    SET
        StatusId    = @StatusId,
        SubmittedAt = CASE
                          WHEN @StatusId = @SubmittedStatusId AND SubmittedAt IS NULL
                          THEN SYSUTCDATETIME()
                          ELSE SubmittedAt
                      END,
        ReviewedBy  = CASE
                          WHEN @StatusId IN (@ApprovedStatusId, @RejectedStatusId)
                          THEN @ReviewedBy
                          ELSE ReviewedBy
                      END,
        ReviewedAt  = CASE
                          WHEN @StatusId IN (@ApprovedStatusId, @RejectedStatusId)
                          THEN SYSUTCDATETIME()
                          ELSE ReviewedAt
                      END
    WHERE ExpenseId = @ExpenseId;
END;
GO

-- ============================================================
-- usp_GetUsers
-- Returns all active users with their role and manager name
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_GetUsers
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        u.UserId,
        u.UserName,
        u.Email,
        u.RoleId,
        ro.RoleName,
        u.ManagerId,
        m.UserName  AS ManagerName,
        u.IsActive,
        u.CreatedAt
    FROM dbo.Users u
    JOIN dbo.Roles ro       ON u.RoleId    = ro.RoleId
    LEFT JOIN dbo.Users m   ON u.ManagerId = m.UserId
    WHERE u.IsActive = 1
    ORDER BY ro.RoleName, u.UserName;
END;
GO

-- ============================================================
-- usp_GetExpenseCategories
-- Returns all active expense categories
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_GetExpenseCategories
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CategoryId, CategoryName, IsActive
    FROM dbo.ExpenseCategories
    WHERE IsActive = 1
    ORDER BY CategoryName;
END;
GO

-- ============================================================
-- usp_GetExpenseStatuses
-- Returns all expense status lookup values
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_GetExpenseStatuses
AS
BEGIN
    SET NOCOUNT ON;
    SELECT StatusId, StatusName
    FROM dbo.ExpenseStatus
    ORDER BY StatusId;
END;
GO

-- ============================================================
-- usp_GetPendingExpensesForManager
-- Returns all Submitted expenses belonging to employees
-- whose ManagerId matches the given manager
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_GetPendingExpensesForManager
    @ManagerId INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SubmittedStatusId INT;
    SELECT @SubmittedStatusId = StatusId FROM dbo.ExpenseStatus WHERE StatusName = 'Submitted';

    SELECT
        e.ExpenseId,
        e.UserId,
        u.UserName,
        u.Email         AS UserEmail,
        e.CategoryId,
        c.CategoryName,
        e.StatusId,
        s.StatusName,
        e.AmountMinor,
        e.Currency,
        e.ExpenseDate,
        e.Description,
        e.ReceiptFile,
        e.SubmittedAt,
        e.ReviewedBy,
        r.UserName      AS ReviewedByName,
        e.ReviewedAt,
        e.CreatedAt
    FROM dbo.Expenses e
    JOIN dbo.Users u               ON e.UserId     = u.UserId
    JOIN dbo.ExpenseCategories c   ON e.CategoryId = c.CategoryId
    JOIN dbo.ExpenseStatus s       ON e.StatusId   = s.StatusId
    LEFT JOIN dbo.Users r          ON e.ReviewedBy = r.UserId
    WHERE e.StatusId = @SubmittedStatusId
      AND u.ManagerId = @ManagerId
    ORDER BY e.SubmittedAt ASC;
END;
GO
