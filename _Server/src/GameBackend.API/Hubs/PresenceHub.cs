using System;
using System.Security.Claims;
using System.Threading.Tasks;
using GameBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace GameBackend.API.Hubs;

// Bắt buộc Client (Unity) phải gửi kèm JWT Token khi kết nối thì mới cho vào Hub này
[Authorize] 
public class PresenceHub : Hub
{
    private readonly IPresenceTracker _tracker;

    // SignalR Hub cũng dùng Dependency Injection giống hệt Controller
    public PresenceHub(IPresenceTracker tracker)
    {
        _tracker = tracker;
    }

    // Hàm này TỰ ĐỘNG CHẠY khi Unity gọi lệnh Connect thành công
    public override async Task OnConnectedAsync()
    {
        // 1. Trích xuất UserId từ Token mà Unity gửi lên
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (userId != null)
        {
            // 2. Lưu vào Tracker (bộ nhớ RAM)
            // Context.ConnectionId là 1 chuỗi string ngẫu nhiên duy nhất cho mỗi thiết bị
            bool isNewOnline = await _tracker.UserConnected(userId, Context.ConnectionId);

            // 3. Nếu user thực sự chuyển từ Offline -> Online (chứ không phải mở thêm tab)
            if (isNewOnline)
            {
                // Broadcast (Gửi tín hiệu) tới TẤT CẢ các client khác đang kết nối
                // để họ cập nhật UI (chữ xanh lá cây)
                await Clients.Others.SendAsync("UserIsOnline", userId);
            }
        }

        await base.OnConnectedAsync();
    }

    // Hàm này TỰ ĐỘNG CHẠY khi Unity đóng game, tắt mạng, hoặc gọi lệnh Disconnect
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (userId != null)
        {
            // 1. Xóa Connection khỏi Tracker
            bool isOffline = await _tracker.UserDisconnected(userId, Context.ConnectionId);

            // 2. Nếu user này mất hoàn toàn kết nối (không còn tab nào mở)
            if (isOffline)
            {
                // Báo cho mọi người khác là thanh niên này vừa offline
                await Clients.Others.SendAsync("UserIsOffline", userId);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }
    public async Task UpdateStatus(GameBackend.Domain.Enums.UserStatus newStatus, string? roomId = null)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null) return;

        await _tracker.SetStatus(userId, newStatus);

        if (!string.IsNullOrEmpty(roomId))
        {
            await _tracker.SetRoom(userId, roomId);
        }
        else if (newStatus == GameBackend.Domain.Enums.UserStatus.Online)
        {
            await _tracker.ClearRoom(userId);
        }
        await Clients.Others.SendAsync("UserStatusChanged", userId, newStatus.ToString());
    }
}