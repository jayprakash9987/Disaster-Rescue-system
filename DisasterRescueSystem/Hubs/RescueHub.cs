using Microsoft.AspNetCore.SignalR;

namespace DisasterRescueSystem.Hubs;

public class RescueHub : Hub
{
    public Task JoinAgency(string agencyId) => Groups.AddToGroupAsync(Context.ConnectionId, $"Agency-{agencyId}");
}
