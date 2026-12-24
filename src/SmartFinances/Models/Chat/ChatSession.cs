namespace SmartFinances.Models.Chat;

public class ChatSession
{
    public string Id { get; set; } = null!;
    public string? Title { get; set; }
    public string SerializedState { get; set; } = null!;
    public Guid? UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
