namespace SmartFinances.Web.Models.EfCore;

public class TrackedBudget
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Category { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal LimitAmount { get; set; }
    public DateTime CreatedAt { get; set; }
}
