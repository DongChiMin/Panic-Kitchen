using System.Security.Claims;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.API.Hubs;

public sealed class CurrentLoginSessionFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var principal = invocationContext.Context.User;
        if (!Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(principal?.FindFirstValue("login_session"), out var sessionId))
            throw new HubException("Login session is no longer active.");

        var db = invocationContext.ServiceProvider.GetRequiredService<GameDbContext>();
        if (!await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsActive && u.CurrentLoginSessionId == sessionId))
            throw new HubException("Login session is no longer active.");
        return await next(invocationContext);
    }
}
