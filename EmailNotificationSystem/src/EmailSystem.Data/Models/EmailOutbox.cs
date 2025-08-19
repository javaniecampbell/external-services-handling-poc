using System;

namespace EmailSystem.Data.Models;

public class EmailOutbox
{
    public Guid Id { get; set; }
    public Guid EmailId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public bool IsProcessed { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }

    public virtual Email Email { get; set; } = null!;
}
