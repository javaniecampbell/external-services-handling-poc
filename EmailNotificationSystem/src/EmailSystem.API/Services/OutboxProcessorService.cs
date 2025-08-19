using EmailSystem.Data;
using EmailSystem.Data.Models;
using SharedServices.Email.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace EmailSystem.API.Services;

public class OutboxProcessorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OutboxProcessorService> _logger;
    private readonly TimeSpan _pollingInterval = TimeSpan.FromSeconds(30);

    public OutboxProcessorService(IServiceProvider serviceProvider, ILogger<OutboxProcessorService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox processor service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxMessages(stoppingToken);
                await Task.Delay(_pollingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing outbox messages");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        _logger.LogInformation("Outbox processor service stopped");
    }

    private async Task ProcessOutboxMessages(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EmailDbContext>();
        var eventPublisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var pendingMessages = await context.EmailOutboxes
            .Where(msg => !msg.IsProcessed)
            .OrderBy(msg => msg.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        if (!pendingMessages.Any())
            return;

        _logger.LogInformation("Processing {Count} outbox messages", pendingMessages.Count);

        foreach (var message in pendingMessages)
        {
            try
            {
                // Update email status to Created
                var email = await context.Emails.FindAsync(message.EmailId);
                if (email != null && email.Status == EmailStatus.Initiated)
                {
                    email.Status = EmailStatus.Created;
                    email.UpdatedAt = DateTime.UtcNow;

                    // Add audit log
                    var auditLog = new EmailAuditLog
                    {
                        Id = Guid.NewGuid(),
                        EmailId = email.Id,
                        Status = EmailStatus.Created,
                        Details = "Email moved to processing queue"
                    };
                    context.EmailAuditLogs.Add(auditLog);

                    // Send SignalR notification
                    await notificationService.NotifyEmailStatusChanged(email.Id, EmailStatus.Created, "Email moved to processing queue", email.ApplicationId);
                }

                // Publish to service bus
                await eventPublisher.PublishAsync(message.Payload, message.EventType, cancellationToken);

                // Mark as processed
                message.IsProcessed = true;
                message.ProcessedAt = DateTime.UtcNow;

                await context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Processed outbox message {MessageId}", message.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process outbox message {MessageId}", message.Id);
            }
        }
    }
}
