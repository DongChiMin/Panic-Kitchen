namespace GameBackend.Application.DTOs.Lobby;

public class CreateLobbyRequest
{
    public string RelayJoinCode { get; set; } = string.Empty;
    public int MaxPlayers { get; set; } = 4;
}

public class JoinLobbyRequest
{
    public string LobbyCode { get; set; } = string.Empty;
}

public class SetMapRequest
{
    public string SelectedMap { get; set; } = string.Empty;
}

public class LobbyResponse
{
    public string LobbyCode { get; set; } = string.Empty;
    public Guid SessionId { get; set; }
    public string RelayJoinCode { get; set; } = string.Empty;
    public string? SelectedMap { get; set; }
    public string Status { get; set; } = string.Empty;
    public int MaxPlayers { get; set; }
    public List<LobbyMemberDto> Members { get; set; } = new();
}

public class LobbyMemberDto
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public bool IsHost { get; set; }
    public DateTime JoinedAt { get; set; }
}

public enum ServerNotificationTitle
{
    DecliningInvitation,
    FailedToJoinLobby,
    KickedFromLobby,
    SignedInElsewhere = 8
}

public class ServerNotificationDto
{
    public ServerNotificationTitle Title { get; set; }
    public string Body { get; set; } = string.Empty;
}

public class LobbyInviteDto
{
    public string InviteId { get; set; } = Guid.NewGuid().ToString();
    public Guid SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string SenderAvatarUrl { get; set; } = string.Empty;
    public string LobbyCode { get; set; } = string.Empty;
    public string StatusLobby { get; set; } = "Pending";
    public int CurrentMembers { get; set; }
    public int MaxMembers { get; set; } = 4;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Yêu cầu xin vào phòng gửi tới host (dùng chung DTO với lời mời: SenderId = người xin vào).
    public bool IsJoinRequest { get; set; }
    public int LifetimeSeconds { get; set; } = 10;
}

public class JoinRequestResultDto
{
    public string RequestId { get; set; } = string.Empty;
    public bool Accepted { get; set; }
    public string LobbyCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
