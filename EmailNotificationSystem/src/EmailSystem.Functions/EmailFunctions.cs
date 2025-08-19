// (Update existing functions)
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using SharedServices.Email.Events;
using SharedServices.Email.Abstractions;
using EmailSystem.Data;
using EmailSystem.Data.Models;
using EmailSystem.Functions.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace EmailSystem.Functions;

public class EmailFunctions
{
    private readonly EmailDbContext _context;
    private readonly IEmailSender _emailSender;
    private readonly ISignalRService _signalRService;
    private readonly ILogger<EmailFunctions> _logger;

    public EmailFunctions(EmailDbContext context, IEmailSender emailSender, ISignalRService signalRService, ILogger<EmailFunctions> logger)
    {
        _context = context;
        _emailSender = emailSender;
        _signalRService = signalRService;
        _logger = logger;
    }

    [Function("EmailProcessor")]
    public async Task<string> RunOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<string>();
        var emailEvent = JsonSerializer.Deserialize<EmailEvent>(input);

        if (emailEvent == null)
        {
            return "Invalid email event";
        }

        _logger.LogInformation("Processing email event for EmailId: {EmailId}", emailEvent.EmailId);

        try
        {
            // Update status to Processing
            await context.CallActivityAsync("UpdateEmailStatus", 
                new { EmailId = emailEvent.EmailId, Status = EmailStatus.Processing, Details = "Email processing started" });

            // Send email
            var result = await context.CallActivityAsync<bool>("SendEmail", emailEvent);

            if (result)
            {
                // Update status to Completed
                await context.CallActivityAsync("UpdateEmailStatus", 
                    new { EmailId = emailEvent.EmailId, Status = EmailStatus.Completed, Details = "Email sent successfully" });
                
                return "Email sent successfully";
            }
            else
            {
                // Update status to Failed
                await context.CallActivityAsync("UpdateEmailStatus", 
                    new { EmailId = emailEvent.EmailId, Status = EmailStatus.Failed, Details = "Email sending failed" });
                
                return "Email sending failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing email {EmailId}", emailEvent.EmailId);
            
            await context.CallActivityAsync("UpdateEmailStatus", 
                new { EmailId = emailEvent.EmailId, Status = EmailStatus.Failed, Details = $"Error: {ex.Message}" });
            
            return $"Error: {ex.Message}";
        }
    }

    [Function("EmailTrigger")]
    public async Task EmailTrigger(
        [ServiceBusTrigger("email-queue", Connection = "ServiceBusConnection")] string queueItem,
        [DurableClient] DurableTaskClient client)
    {
        _logger.LogInformation("Email trigger received: {QueueItem}", queueItem);

        var instanceId = Guid.NewGuid().ToString();
        await client.ScheduleNewOrchestrationInstanceAsync("EmailProcessor", queueItem, instanceId);
        
        _logger.LogInformation("Started orchestration with ID: {InstanceId}", instanceId);
    }

    [Function("SendEmail")]
    public async Task<bool> SendEmail([ActivityTrigger] EmailEvent emailEvent)
    {
        try
        {
            var request = new SharedServices.Email.Models.EmailRequest
            {
                TemplateId = emailEvent.TemplateId,
                Recipients = emailEvent.Recipients,
                Tokens = emailEvent.Tokens,
                Subject = emailEvent.Subject
            };

            var response = await _emailSender.SendAsync(request);
            return response.Success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email for EmailId: {EmailId}", emailEvent.EmailId);
            return false;
        }
    }

    [Function("UpdateEmailStatus")]
    public async Task UpdateEmailStatus([ActivityTrigger] dynamic input)
    {
        var emailId = Guid.Parse(input.EmailId.ToString());
        var status = Enum.Parse<EmailStatus>(input.Status.ToString());
        var details = input.Details?.ToString();

        var email = await _context.Emails.FindAsync(emailId);
        if (email != null)
        {
            email.Status = status;
            email.UpdatedAt = DateTime.UtcNow;

            var auditLog = new EmailAuditLog
            {
                Id = Guid.NewGuid(),
                EmailId = emailId,
                Status = status,
                Details = details
            };

            _context.EmailAuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            // Send SignalR notification
            await _signalRService.NotifyEmailStatusChanged(emailId, status.ToString(), details, email.ApplicationId);

            _logger.LogInformation("Updated email {EmailId} status to {Status}", emailId, status);
        }
    }
}
