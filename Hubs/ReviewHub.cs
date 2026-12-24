using Microsoft.AspNetCore.SignalR;

namespace Restoran.Mvc.Hubs;

public class ReviewHub : Hub
{
    public Task Join(string slug) => Groups.AddToGroupAsync(Context.ConnectionId, slug);
}
