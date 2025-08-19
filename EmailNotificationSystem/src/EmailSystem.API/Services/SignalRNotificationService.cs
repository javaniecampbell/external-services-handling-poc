using Microsoft.AspNetCore.SignalR;
using EmailSystem.API.Hubs;
using EmailSystem.Data.Models;

namespace EmailSystem.API.Services;

public interface INotificationService
{
    Task NotifyEmailStatusChanged(Guid emailId, EmailStatus status, string? details = null, Guid? applicationId = null);
    Task NotifyApplicationCreated(Guid applicationId, string applicantName, string applicationType);
    Task NotifyEmailStats(int totalEmails, int completed, int failed, double successRate);
    Task NotifySystemAlert(string message, string level = "info");
}

public class SignalRNotificationService : INotificationService
{
    private readonly IHubContext<EmailNotificationHub> _hubContext;
    private readonly ILogger<SignalRNotificationService> _logger;

    public SignalRNotificationService(IHubContext<EmailNotificationHub> hubContext, ILogger<SignalRNotificationService> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyEmailStatusChanged(Guid emailId, EmailStatus status, string? details = null, Guid? applicationId = null)
    {
        try
        {
            var notification = new
            {
                EmailId = emailId,
                Status = status.ToString(),
                Details = details,
                Timestamp = DateTime.UtcNow,
                ApplicationId = applicationId
            };

            // Notify administrators
            await _hubContext.Clients.Group("Administrators").SendAsync("EmailStatusChanged", notification);

            // Notify specific application group if available
            if (applicationId.HasValue)
            {
                await _hubContext.Clients.Group($"Application_{applicationId}")
                    .SendAsync("ApplicationEmailStatusChanged", notification);
            }

            _logger.LogInformation("Sent SignalR notification for email {EmailId} status change to {Status}", emailId, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SignalR notification for email status change");
        }
    }

    public async Task NotifyApplicationCreated(Guid applicationId, string applicantName, string applicationType)
    {
        try
        {
            var notification = new
            {
                ApplicationId = applicationId,
                ApplicantName = applicantName,
                ApplicationType = applicationType,
                Timestamp = DateTime.UtcNow
            };

            await _hubContext.Clients.Group("Administrators").SendAsync("ApplicationCreated", notification);
            _logger.LogInformation("Sent SignalR notification for new application {ApplicationId}", applicationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SignalR notification for application creation");
        }
    }

    public async Task NotifyEmailStats(int totalEmails, int completed, int failed, double successRate)
    {
        try
        {
            var stats = new
            {
                TotalEmails = totalEmails,
                Completed = completed,
                Failed = failed,
                SuccessRate = successRate,
                Processing = totalEmails - completed - failed,
                Timestamp = DateTime.UtcNow
            };

            await _hubContext.Clients.Group("Administrators").SendAsync("EmailStatsUpdated", stats);
            _logger.LogInformation("Sent SignalR notification for email stats update");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SignalR notification for email stats");
        }
    }

    public async Task NotifySystemAlert(string message, string level = "info")
    {
        try
        {
            var alert = new
            {
                Message = message,
                Level = level,
                Timestamp = DateTime.UtcNow
            };

            await _hubContext.Clients.Group("Administrators").SendAsync("SystemAlert", alert);
            _logger.LogInformation("Sent SignalR system alert: {Message}", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SignalR system alert");
        }
    }
}
