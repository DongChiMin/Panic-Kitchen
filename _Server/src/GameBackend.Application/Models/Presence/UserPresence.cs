using System.Collections.Concurrent;
using GameBackend.Domain.Enums;

namespace GameBackend.Application.Models.Presence;

public class UserPresence
{
    public string UserId { get; }

    public ConcurrentDictionary<string, byte> Connections { get; } = new();

    public UserStatus Status { get; private set; }

    public string? CurrentRoomId { get; private set; }
    
    // Khóa nội bộ để bảo vệ toàn vẹn dữ liệu cho từng User cụ thể (Granular Lock)
    private readonly object _lock = new();

    public UserPresence(string userId)
    {
        UserId = userId;
        Status = UserStatus.Offline;
    }

    public bool AddConnection(string connectionId)
    {
        lock (_lock)
        {
            Connections.TryAdd(connectionId, 0);
            
            if (Status == UserStatus.Offline)
            {
                Status = UserStatus.Online;
                return true; // Vừa chuyển từ Offline -> Online
            }
            
            // Nếu đã Online, InLobby, InGame thì giữ nguyên
            return false;
        }
    }

    public bool RemoveConnection(string connectionId)
    {
        lock (_lock)
        {
            if (!Connections.TryRemove(connectionId, out _)) return false;

            if (Connections.IsEmpty)
            {
                Status = UserStatus.Offline;
                CurrentRoomId = null; // Tự động dọn phòng khi disconnect hoàn toàn
                return true; // Vừa mất connection cuối cùng
            }
            
            return false; // Vẫn còn connection khác
        }
    }

    public void ReplaceConnections()
    {
        lock (_lock)
        {
            Connections.Clear();
            Status = UserStatus.Offline;
            CurrentRoomId = null;
        }
    }

    public void SetStatus(UserStatus status)
    {
        lock (_lock)
        {
            // Ngăn chặn việc set Status tùy tiện nếu user không có connection nào
            if (Connections.IsEmpty) return;

            Status = status;
        }
    }

    public void SetRoom(string roomId)
    {
        lock (_lock)
        {
            if (Connections.IsEmpty) return;
            CurrentRoomId = roomId;
        }
    }

    public void ClearRoom()
    {
        lock (_lock)
        {
            CurrentRoomId = null;
        }
    }
}
