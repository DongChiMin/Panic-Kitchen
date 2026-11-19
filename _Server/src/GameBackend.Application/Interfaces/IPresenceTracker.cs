using System.Collections.Generic;
using System.Threading.Tasks;
using GameBackend.Application.Models.Presence;
using GameBackend.Domain.Enums;

namespace GameBackend.Application.Interfaces;

public interface IPresenceTracker
{
    Task<bool> UserConnected(string userId, string connectionId);
    Task<bool> UserDisconnected(string userId, string connectionId);
    Task ReplaceSession(string userId);
    Task SetStatus(string userId, UserStatus status);
    Task SetRoom(string userId, string roomId);
    Task ClearRoom(string userId);
    Task<UserPresence?> GetPresence(string userId);
    Task<List<UserPresence>> GetOnlineUsers();
}
