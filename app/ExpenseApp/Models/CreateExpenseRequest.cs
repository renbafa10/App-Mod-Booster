using System.ComponentModel.DataAnnotations;

namespace ExpenseApp.Models;

public class CreateExpenseRequest
{
    [Required]
    public int UserId { get; set; }

    [Required]
    public int CategoryId { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Amount must be greater than zero")]
    public int AmountMinor { get; set; }

    public string Currency { get; set; } = "GBP";

    [Required]
    public DateTime ExpenseDate { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }
}
