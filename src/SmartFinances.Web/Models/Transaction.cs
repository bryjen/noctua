namespace SmartFinances.Web.Models;

public class Transaction
{
    public int Id { get; set; }
    public string? Filter { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string SubDescription { get; set; } = string.Empty;
    public string? Merchant { get; set; }
    public string? Category { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Balance { get; set; }
}
