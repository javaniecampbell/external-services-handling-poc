using Microsoft.AspNetCore.SignalR;

namespace EmailSystem.API.Hubs;

public class EmailNotificationHub : Hub
{
    public async Task JoinApplicationGroup(string applicationId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"Application_{applicationId}");
    }

    public async Task LeaveApplicationGroup(string applicationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Application_{applicationId}");
    }

    public async Task JoinAdminGroup()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "Administrators");
    }

    public async Task LeaveAdminGroup()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Administrators");
    }

    public override async Task OnConnectedAsync()
    {
        await Clients.Caller.SendAsync("Connected", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}
