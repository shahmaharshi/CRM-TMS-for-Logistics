using AutoTransport.Infrastructure.Services;
using Microsoft.AspNetCore.SignalR;

namespace AutoTransport.Web.Hubs;

// Inherits from AppNotificationHub (defined in Infrastructure) 
// so SignalR DI resolves IHubContext<AppNotificationHub> correctly
public class NotificationHub : AppNotificationHub
{
    public async Task JoinTenant(string tenantId)
        => await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant_{tenantId}");

    public override async Task OnConnectedAsync()
    {
        var tenantId = Context.GetHttpContext()?.Session.GetString("TenantId");
        if (!string.IsNullOrEmpty(tenantId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant_{tenantId}");
        await base.OnConnectedAsync();
    }
}
