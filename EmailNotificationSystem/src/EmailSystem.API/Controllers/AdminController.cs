using Microsoft.AspNetCore.Mvc;
using EmailSystem.Data;
using EmailSystem.Data.Models;
using Microsoft.EntityFrameworkCore;
using EmailSystem.API.DTOs;

namespace EmailSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly EmailDbContext _context;
    private readonly ILogger<AdminController> _logger;

    public AdminController(EmailDbContext context, ILogger<AdminController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet("applications")]
    public async Task<ActionResult<IEnumerable<ApplicationResponseDto>>> GetApplications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var applications = await _context.Applications
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new ApplicationResponseDto
            {
                ApplicationId = a.Id,
                Status = a.Status,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(applications);
    }

    [HttpGet("email-stats")]
    public async Task<ActionResult<EmailStatsDto>> GetEmailStats(CancellationToken cancellationToken = default)
    {
        var stats = await _context.Emails
            .GroupBy(e => e.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var totalEmails = stats.Sum(s => s.Count);
        var completed = stats.FirstOrDefault(s => s.Status == EmailStatus.Completed)?.Count ?? 0;
        var failed = stats.FirstOrDefault(s => s.Status == EmailStatus.Failed)?.Count ?? 0;
        var processing = stats.FirstOrDefault(s => s.Status == EmailStatus.Processing)?.Count ?? 0;

        var successRate = totalEmails > 0 ? (double)completed / totalEmails * 100 : 0;

        return Ok(new EmailStatsDto
        {
            TotalEmails = totalEmails,
            Completed = completed,
            Failed = failed,
            Processing = processing,
            SuccessRate = successRate
        });
    }

    [HttpPost("emails/{emailId}/retry")]
    public async Task<IActionResult> RetryFailedEmail(Guid emailId, CancellationToken cancellationToken = default)
    {
        var email = await _context.Emails.FindAsync(emailId);
        
        if (email == null)
            return NotFound();

        if (email.Status != EmailStatus.Failed)
            return BadRequest("Only failed emails can be retried");

        // Reset email status and create new outbox entry
        email.Status = EmailStatus.Initiated;
        email.UpdatedAt = DateTime.UtcNow;

        var auditLog = new EmailAuditLog
        {
            Id = Guid.NewGuid(),
            EmailId = emailId,
            Status = EmailStatus.Initiated,
            Details = "Email retry requested by admin"
        };

        _context.EmailAuditLogs.Add(auditLog);

        // Create new outbox entry for retry
        var emailEvent = new
        {
            EmailId = email.Id,
            TemplateId = email.TemplateId,
            Recipients = System.Text.Json.JsonSerializer.Deserialize<string[]>(email.Recipients),
            Tokens = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(email.TokensJson),
            Subject = email.Subject
        };

        var outboxEntry = new EmailOutbox
        {
            Id = Guid.NewGuid(),
            EmailId = email.Id,
            EventType = "EmailRequested",
            Payload = System.Text.Json.JsonSerializer.Serialize(emailEvent)
        };

        _context.EmailOutboxes.Add(outboxEntry);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Email {EmailId} retry requested", emailId);

        return Ok(new { message = "Email retry initiated" });
    }
}
