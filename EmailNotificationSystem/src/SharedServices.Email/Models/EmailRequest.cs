namespace SharedServices.Email.Models;

public class EmailRequest
{
    public string TemplateId { get; set; } = string.Empty;
    public string[] Recipients { get; set; } = Array.Empty<string>();
    public Dictionary<string, object> Tokens { get; set; } = new();
    public string Subject { get; set; } = string.Empty;
    public int Priority { get; set; } = 1;
}

public class EmailResponse
{
    public bool Success { get; set; }
    public string? MessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime SentAt { get; set; }
}
