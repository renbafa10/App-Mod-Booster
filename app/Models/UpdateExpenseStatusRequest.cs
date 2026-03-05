namespace ExpenseManagement.Models;

public class UpdateExpenseStatusRequest
{
    public int ExpenseId { get; set; }
    public int StatusId { get; set; }
    public int? ReviewedBy { get; set; }
}
