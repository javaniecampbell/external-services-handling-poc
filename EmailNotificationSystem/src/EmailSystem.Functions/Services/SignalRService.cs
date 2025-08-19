using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace EmailSystem.Functions.Services;

public interface ISignalRService
{
    Task NotifyEmailStatusChanged(Guid emailId, string status, string? details = null, Guid? applicationId = null);
    Task StartConnectionAsync();
    Task StopConnectionAsync();
}

public class SignalRService : ISignalRService, IDisposable
{
    private readonly HubConnection _connection;
    private readonly ILogger<SignalRService> _logger;
    private bool _disposed = false;

    public SignalRService(IConfiguration configuration, ILogger<SignalRService> logger)
    {
        _logger = logger;
        var hubUrl = configuration["SignalRHubUrl"] ?? "http://api:80/emailHub";
        
        _connection = new HubConnectionBuilder()
            .WithUrl(hubUrl)
            .WithAutomaticReconnect()
            .Build();

        _connection.Reconnecting += (error) =>
        {
            _logger.LogWarning("SignalR connection reconnecting: {Error}", error?.Message);
            return Task.CompletedTask;
        };

        _connection.Reconnected += (connectionId) =>
        {
            _logger.LogInformation("SignalR connection reconnected: {ConnectionId}", connectionId);
            return Task.CompletedTask;
        };

        _connection.Closed += (error) =>
        {
            _logger.LogWarning("SignalR connection closed: {Error}", error?.Message);
            return Task.CompletedTask;
        };
    }

    public async Task StartConnectionAsync()
    {
        try
        {
            if (_connection.State == HubConnectionState.Disconnected)
            {
                await _connection.StartAsync();
                _logger.LogInformation("SignalR connection started");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start SignalR connection");
        }
    }

    public async Task StopConnectionAsync()
    {
        try
        {
            if (_connection.State == HubConnectionState.Connected)
            {
                await _connection.StopAsync();
                _logger.LogInformation("SignalR connection stopped");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to stop SignalR connection");
        }
    }

    public async Task NotifyEmailStatusChanged(Guid emailId, string status, string? details = null, Guid? applicationId = null)
    {
        try
        {
            if (_connection.State != HubConnectionState.Connected)
            {
                await StartConnectionAsync();
            }

            var notification = new
            {
                EmailId = emailId,
                Status = status,
                Details = details,
                Timestamp = DateTime.UtcNow,
                ApplicationId = applicationId
            };

            await _connection.InvokeAsync("SendEmailStatusUpdate", notification);
            _logger.LogInformation("Sent SignalR notification for email {EmailId} status change to {Status}", emailId, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SignalR notification for email status change");
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _connection?.DisposeAsync().AsTask().Wait();
            _disposed = true;
        }
    }
}
