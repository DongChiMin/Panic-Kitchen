using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameBackend.Application.Interfaces;
using GameBackend.Application.Models.Presence;
using GameBackend.Domain.Enums;

namespace GameBackend.Infrastructure.SignalR;

public class PresenceTracker : IPresenceTracker
{
    private readonly ConcurrentDictionary<string, UserPresence> _users = new();
    private readonly object _gate = new();

    public Task ReplaceSession(string userId)
    {
        lock (_gate)
        {
            if (_users.TryRemove(userId, out var presence)) presence.ReplaceConnections();
        }
        return Task.CompletedTask;
    }

    public Task<bool> UserConnected(string userId, string connectionId)
    {
        lock (_gate)
        {
            var presence = _users.GetOrAdd(userId, id => new UserPresence(id));
            bool wentOnline = presence.AddConnection(connectionId);
            return Task.FromResult(wentOnline);
        }
    }

    public Task<bool> UserDisconnected(string userId, string connectionId)
    {
        lock (_gate)
        {
            if (_users.TryGetValue(userId, out var presence))
            {
                bool wentOffline = presence.RemoveConnection(connectionId);
                if (wentOffline) _users.TryRemove(userId, out _);
                return Task.FromResult(wentOffline);
            }

            return Task.FromResult(false);
        }
    }

    public Task SetStatus(string userId, UserStatus status)
    {
        if (_users.TryGetValue(userId, out var presence))
        {
            presence.SetStatus(status);
        }
        return Task.CompletedTask;
    }

    public Task SetRoom(string userId, string roomId)
    {
        if (_users.TryGetValue(userId, out var presence))
        {
            presence.SetRoom(roomId);
        }
        return Task.CompletedTask;
    }

    public Task ClearRoom(string userId)
    {
        if (_users.TryGetValue(userId, out var presence))
        {
            presence.ClearRoom();
        }
        return Task.CompletedTask;
    }

    public Task<UserPresence?> GetPresence(string userId)
    {
        _users.TryGetValue(userId, out var presence);
        return Task.FromResult(presence);
    }

    public Task<List<UserPresence>> GetOnlineUsers()
    {
        var onlineUsers = _users.Values
            .Where(x => x.Status != UserStatus.Offline)
            .ToList();
            
        return Task.FromResult(onlineUsers);
    }
}
