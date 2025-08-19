using System;
using System.Collections.Generic;

namespace EmailSystem.Data.Models;

public class Email
{
    public Guid Id { get; set; }
    public string TemplateId { get; set; } = string.Empty;
    public string TemplateVersion { get; set; } = "1.0";
    public string Subject { get; set; } = string.Empty;
    public string TokensJson { get; set; } = "{}";
    public string Recipients { get; set; } = string.Empty; // JSON array
    public EmailStatus Status { get; set; } = EmailStatus.Initiated;
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Foreign key
    public Guid? ApplicationId { get; set; }
    public virtual Application? Application { get; set; }

    public virtual ICollection<EmailAuditLog> AuditLogs { get; set; } = new List<EmailAuditLog>();
}

public enum EmailStatus
{
    Initiated = 0,
    Created = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4
}
