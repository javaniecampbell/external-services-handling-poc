namespace SharedServices.Email.Events;

public class EmailEvent
{
    public Guid EmailId { get; set; }
    public string TemplateId { get; set; } = string.Empty;
    public string[] Recipients { get; set; } = Array.Empty<string>();
    public Dictionary<string, object> Tokens { get; set; } = new();
    public string Subject { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
