
namespace GameStore.Api.Entities;

public class Conversation
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "anonymous";

    public string? Title { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public List<ChatMessage> Messages { get; set; } = [];
}