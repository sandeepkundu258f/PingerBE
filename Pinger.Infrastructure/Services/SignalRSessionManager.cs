using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pinger.Infrastructure.Persistence;

namespace Pinger.Infrastructure.Services;

public class SignalRSessionManager(IServiceScopeFactory scopeFactory)
{
    private readonly ConcurrentDictionary<string, HubCallerContext> _activeSessions = new();

    public void RegisterSession(string sessionId, HubCallerContext  hubCallerContext)
    {
        _activeSessions[sessionId] = hubCallerContext;
    }

    public void UnregisterSession(string sessionId)
    {
        _activeSessions.TryRemove(sessionId, out _);
    }

    /// <summary>
    /// Resolves the userId owning a session id: from the live hub connection when
    /// the device is online, otherwise from the persisted session row.
    /// </summary>
    public async Task<int?> ResolveUserIdForSession(string sessionId, IServiceProvider scopeProvider)
    {
        if (_activeSessions.TryGetValue(sessionId, out var callerContext))
        {
            var userIdString = callerContext.UserIdentifier;
            if (int.TryParse(userIdString, out var liveUserId))
                return liveUserId;
        }

        if (Guid.TryParse(sessionId, out var sessionGuid))
        {
            using var scope = scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userSession = await dbContext.UserSessions.AsNoTracking()
                .SingleOrDefaultAsync(x => x.SessionId == sessionGuid);
            return userSession?.UserId;
        }

        return null;
    }

    public async Task<bool> KickSession(string sessionId)
    {
        if (_activeSessions.TryRemove(sessionId, out var callerContext))
        {
            if (Guid.TryParse(sessionId, out var sessionGuid))
            {
                using (var scope = scopeFactory.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    var userSession = await dbContext.UserSessions.SingleOrDefaultAsync(x => x.SessionId == sessionGuid);
                    if (userSession != null)
                    {
                        dbContext.UserSessions.Remove(userSession);
                        await dbContext.SaveChangesAsync();
                    }
                }
            }

            // Abort the connection; the client detects the server-initiated close and logs out.
            callerContext.Abort();
            return true;
        }
        return false;
    }
}