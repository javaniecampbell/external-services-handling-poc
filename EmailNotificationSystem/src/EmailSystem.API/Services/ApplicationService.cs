using EmailSystem.Data;
using EmailSystem.Data.Models;
using EmailSystem.API.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using SharedServices.Email.Events;

namespace EmailSystem.API.Services;

public class ApplicationService
{
    private readonly EmailDbContext _context;
    private readonly ILogger<ApplicationService> _logger;

    public ApplicationService(EmailDbContext context, ILogger<ApplicationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ApplicationResponseDto> CreateApplicationAsync(ApplicationRequestDto request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        
        try
        {
            // Create application
            var application = new Application
            {
                Id = Guid.NewGuid(),
                ApplicantName = request.ApplicantName,
                ApplicantEmail = request.ApplicantEmail,
                ApplicationType = request.ApplicationType,
                Status = "Submitted"
            };

            _context.Applications.Add(application);

            // Create email record
            var email = new Email
            {
                Id = Guid.NewGuid(),
                TemplateId = GetTemplateId(request.ApplicationType),
                Subject = $"Application Confirmation - {request.ApplicationType}",
                Recipients = JsonSerializer.Serialize(new[] { request.ApplicantEmail }),
                TokensJson = JsonSerializer.Serialize(new Dictionary<string, object>
                {
                    ["ApplicantName"] = request.ApplicantName,
                    ["ApplicationType"] = request.ApplicationType,
                    ["ApplicationId"] = application.Id,
                    ["AdditionalData"] = request.AdditionalData
                }),
                ApplicationId = application.Id,
                Status = EmailStatus.Initiated
            };

            _context.Emails.Add(email);

            // Create audit log
            var auditLog = new EmailAuditLog
            {
                Id = Guid.NewGuid(),
                EmailId = email.Id,
                Status = EmailStatus.Initiated,
                Details = "Email request created for application submission"
            };

            _context.EmailAuditLogs.Add(auditLog);

            // Create outbox entry
            var emailEvent = new EmailEvent
            {
                EmailId = email.Id,
                TemplateId = email.TemplateId,
                Recipients = new[] { request.ApplicantEmail },
                Tokens = JsonSerializer.Deserialize<Dictionary<string, object>>(email.TokensJson) ?? new(),
                Subject = email.Subject
            };

            var outboxEntry = new EmailOutbox
            {
                Id = Guid.NewGuid(),
                EmailId = email.Id,
                EventType = "EmailRequested",
                Payload = JsonSerializer.Serialize(emailEvent)
            };

            _context.EmailOutboxes.Add(outboxEntry);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("Application {ApplicationId} created successfully", application.Id);

            return new ApplicationResponseDto
            {
                ApplicationId = application.Id,
                Status = application.Status,
                CreatedAt = application.CreatedAt
            };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to create application");
            throw;
        }
    }

    public async Task<IEnumerable<EmailAuditResponseDto>> GetEmailAuditAsync(Guid? applicationId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.EmailAuditLogs
            .Include(log => log.Email)
            .AsQueryable();

        if (applicationId.HasValue)
        {
            query = query.Where(log => log.Email.ApplicationId == applicationId);
        }

        var auditLogs = await query
            .OrderByDescending(log => log.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return auditLogs.Select(log => new EmailAuditResponseDto
        {
            EmailId = log.EmailId,
            Status = log.Status.ToString(),
            Details = log.Details,
            CreatedAt = log.CreatedAt
        });
    }

    private static string GetTemplateId(string applicationType)
    {
        return applicationType.ToLower() switch
        {
            "loan" => "loan-confirmation",
            "account" => "account-confirmation",
            "card" => "card-confirmation",
            _ => "general-confirmation"
        };
    }
}
