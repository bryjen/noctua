namespace SmartFinances.Models.Chat;

public class ChatMessage
{
    public string? Key { get; set; }

    public string? SessionId { get; set; }

    public DateTime? Timestamp { get; set; }

    public string? SerializedMessage { get; set; }

    public string? MessageText { get; set; }

    // Out-of-band tags emitted during plugin execution.
    public string? EmittedTags { get; set; }
}
