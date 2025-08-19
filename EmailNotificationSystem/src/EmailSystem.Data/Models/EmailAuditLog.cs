using System;

namespace EmailSystem.Data.Models;

public class EmailAuditLog
{
    public Guid Id { get; set; }
    public Guid EmailId { get; set; }
    public EmailStatus Status { get; set; }
    public string? Details { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual Email Email { get; set; } = null!;
}
