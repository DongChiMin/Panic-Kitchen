using GameBackend.Application.DTOs.Lobby;
using GameBackend.Application.Interfaces;
using GameBackend.Domain.Entities;
using GameBackend.Domain.Enums;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.Infrastructure.Services;

public class LobbyService : ILobbyService
{
    private readonly GameDbContext _db;
    private static readonly Random _rng = new();

    public LobbyService(GameDbContext db)
    {
        _db = db;
    }

    public async Task<LobbyResponse> CreateLobbyAsync(Guid hostUserId, CreateLobbyRequest request)
    {
        if (request.MaxPlayers != 4)
            throw new InvalidOperationException("Lobby size must be exactly 4 players.");
        if (string.IsNullOrWhiteSpace(request.RelayJoinCode) || request.RelayJoinCode.Length > 50)
            throw new InvalidOperationException("A valid Relay join code is required.");

        await CleanupUserLobbiesAsync(hostUserId);

        string code = await GenerateUniqueLobbyCodeAsync();
        var sessionId = Guid.NewGuid();

        var lobby = new Lobby
        {
            Id            = code,
            SessionId     = sessionId,
            HostUserId    = hostUserId,
            RelayJoinCode = request.RelayJoinCode,
            MaxPlayers    = request.MaxPlayers,
            Status        = LobbyStatus.Pending,
        };

        var member = new LobbyMember
        {
            LobbyId   = code,
            SessionId = sessionId,
            UserId    = hostUserId,
        };

        _db.Lobbies.Add(lobby);
        _db.LobbyMembers.Add(member);
        await _db.SaveChangesAsync();

        return await BuildResponseAsync(lobby);
    }

    public async Task<LobbyResponse> JoinLobbyAsync(Guid userId, string lobbyCode)
    {

        await CleanupUserLobbiesAsync(userId, lobbyCode);

        await using var tx = await _db.Database.BeginTransactionAsync();

        var lobby = await _db.Lobbies
            .FromSqlInterpolated($"SELECT * FROM \"Lobbies\" WHERE \"Id\" = {lobbyCode} FOR UPDATE")
            .FirstOrDefaultAsync();

        if (lobby == null)
            throw new InvalidOperationException("Phòng không tồn tại.");

        if (lobby.Status != LobbyStatus.Pending)
            throw new InvalidOperationException(lobby.Status == LobbyStatus.Playing
                ? "Trận đấu đã bắt đầu."
                : "Phòng không khả dụng.");

        var members = await _db.LobbyMembers.Where(m => m.LobbyId == lobbyCode).ToListAsync();
        if (members.Any(m => m.UserId == userId))
        {
            await tx.CommitAsync();
            return await GetLobbyAsync(lobbyCode) ?? throw new InvalidOperationException("Lobby is no longer available.");
        }

        if (members.Count >= 4)
            throw new InvalidOperationException("Phòng đã đầy.");

        var member = new LobbyMember
        {
            LobbyId   = lobbyCode,
            SessionId = lobby.SessionId,
            UserId    = userId,
        };

        _db.LobbyMembers.Add(member);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException("Player already belongs to a lobby or the room became full.");
        }
        await tx.CommitAsync();

        return await BuildResponseAsync(lobby);
    }

    public async Task LeaveLobbyAsync(Guid userId, string lobbyCode)
    {
        await _db.Users.Where(u => u.Id == userId && u.RecoveryLobbyCode == lobbyCode)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.RecoveryLobbyCode, (string?)null)
                .SetProperty(u => u.RecoveryExpiresAt, (DateTime?)null));
        var lobby = await _db.Lobbies
            .Include(l => l.Members)
            .FirstOrDefaultAsync(l => l.Id == lobbyCode);

        if (lobby == null) return;

        if (lobby.HostUserId == userId)
        {
            await CloseLobbyInternalAsync(lobby);
        }
        else
        {
            var member = lobby.Members.FirstOrDefault(m => m.UserId == userId);
            if (member != null) _db.LobbyMembers.Remove(member);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<Guid> KickPlayerAsync(Guid hostUserId, string lobbyCode, string targetUserId)
    {
        if (!Guid.TryParse(targetUserId, out var targetId))
            throw new InvalidOperationException("Invalid target user ID.");

        var lobby = await _db.Lobbies
            .Include(l => l.Members)
            .FirstOrDefaultAsync(l => l.Id == lobbyCode && l.HostUserId == hostUserId);

        if (lobby == null)
            throw new InvalidOperationException("Không có quyền hoặc phòng không tồn tại.");

        var member = lobby.Members.FirstOrDefault(m => m.UserId == targetId);
        if (member == null) return targetId;

        _db.LobbyMembers.Remove(member);
        await _db.SaveChangesAsync();

        return targetId;
    }

    public async Task CloseLobbyAsync(Guid hostUserId, string lobbyCode)
    {
        var lobby = await _db.Lobbies
            .Include(l => l.Members)
            .FirstOrDefaultAsync(l => l.Id == lobbyCode && l.HostUserId == hostUserId);

        if (lobby == null) return;
        await CloseLobbyInternalAsync(lobby);
    }

    public async Task HeartbeatAsync(Guid hostUserId, string lobbyCode)
    {
        var lobby = await _db.Lobbies
            .FirstOrDefaultAsync(l => l.Id == lobbyCode && l.HostUserId == hostUserId);

        if (lobby == null) return;

        lobby.LastHeartbeatAt = DateTime.UtcNow;
        lobby.UpdatedAt       = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task SetMapAsync(Guid hostUserId, string lobbyCode, string selectedMap)
    {
        if (string.IsNullOrWhiteSpace(selectedMap) || selectedMap.Length > 100)
            throw new InvalidOperationException("A valid map selection is required.");
        var lobby = await _db.Lobbies
            .FirstOrDefaultAsync(l => l.Id == lobbyCode && l.HostUserId == hostUserId);

        if (lobby == null)
            throw new InvalidOperationException("Không có quyền hoặc phòng không tồn tại.");
        if (lobby.Status != LobbyStatus.Pending)
            throw new InvalidOperationException("Map selection is closed after the game starts.");

        lobby.SelectedMap = selectedMap;
        lobby.UpdatedAt   = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task StartGameAsync(Guid hostUserId, string lobbyCode)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var lobby = await _db.Lobbies
            .FromSqlInterpolated($"SELECT * FROM \"Lobbies\" WHERE \"Id\" = {lobbyCode} AND \"HostUserId\" = {hostUserId} FOR UPDATE")
            .FirstOrDefaultAsync();

        if (lobby == null)
            throw new InvalidOperationException("Không có quyền hoặc phòng không tồn tại.");

        if (lobby.Status != LobbyStatus.Pending)
            throw new InvalidOperationException("Lobby is not pending.");

        var members = await _db.LobbyMembers.Where(m => m.LobbyId == lobbyCode).ToListAsync();
        if (members.Count == 0 || members.Any(m => m.UserId != hostUserId && !m.IsReady))
            throw new InvalidOperationException("All lobby members must be ready before the game starts.");

        if (string.IsNullOrEmpty(lobby.SelectedMap))
            throw new InvalidOperationException("Chưa chọn màn chơi.");

        lobby.Status    = LobbyStatus.Playing;
        lobby.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    /// <summary>
    /// Mở lại lobby sau khi ván kết thúc (Return to Room từ Level Summary): Playing → Pending để
    /// host chọn lại map và start ván mới. Trạng thái Ready của thành viên giữ nguyên (client vẫn
    /// hiển thị đúng những gì đang có), SelectedMap cũng giữ nguyên làm mặc định.
    /// </summary>
    public async Task EndGameAsync(Guid hostUserId, string lobbyCode)
    {
        var lobby = await _db.Lobbies
            .FirstOrDefaultAsync(l => l.Id == lobbyCode && l.HostUserId == hostUserId);

        if (lobby == null)
            throw new InvalidOperationException("Không có quyền hoặc phòng không tồn tại.");

        if (lobby.Status != LobbyStatus.Playing) return;

        lobby.Status    = LobbyStatus.Pending;
        lobby.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task SetReadyAsync(Guid userId, string lobbyCode, bool isReady)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var lobby = await _db.Lobbies
            .FromSqlInterpolated($"SELECT * FROM \"Lobbies\" WHERE \"Id\" = {lobbyCode} FOR UPDATE")
            .FirstOrDefaultAsync();
        var member = await _db.LobbyMembers.FirstOrDefaultAsync(m => m.LobbyId == lobbyCode && m.UserId == userId);
        if (lobby == null || lobby.Status != LobbyStatus.Pending || member == null)
            throw new InvalidOperationException("You are not a member of an open lobby.");
        member.IsReady = isReady;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<LobbyResponse?> GetLobbyAsync(string lobbyCode)
    {
        var lobby = await _db.Lobbies
            .Include(l => l.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(l => l.Id == lobbyCode);

        return lobby == null ? null : await BuildResponseAsync(lobby);
    }

    public async Task<LobbyResponse?> GetCurrentLobbyByUserAsync(Guid userId)
    {
        var member = await _db.LobbyMembers
            .Include(m => m.Lobby).ThenInclude(l => l.Members).ThenInclude(m => m.User)
            .Where(m => m.UserId == userId && m.Lobby.Status != LobbyStatus.Inactive)
            .OrderByDescending(m => m.JoinedAt)
            .FirstOrDefaultAsync();

        return member == null ? null : await BuildResponseAsync(member.Lobby);
    }

    private async Task CloseLobbyInternalAsync(Lobby lobby)
    {

        _db.LobbyMembers.RemoveRange(lobby.Members);
        lobby.Status        = LobbyStatus.Inactive;
        lobby.RelayJoinCode = null;
        lobby.UpdatedAt     = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private async Task CleanupUserLobbiesAsync(Guid userId, string? exceptLobbyCode = null)
    {

        var existing = await _db.LobbyMembers
            .Include(m => m.Lobby).ThenInclude(l => l.Members)
            .Where(m => m.UserId == userId && m.Lobby.Status != LobbyStatus.Inactive && m.LobbyId != exceptLobbyCode)
            .ToListAsync();

        foreach (var m in existing)
        {
            if (m.Lobby.HostUserId == userId)
                await CloseLobbyInternalAsync(m.Lobby);
            else
            {
                _db.LobbyMembers.Remove(m);
                await _db.SaveChangesAsync();
            }
        }
    }

    private async Task<string> GenerateUniqueLobbyCodeAsync()
    {
        string code;
        do
        {
            code = _rng.Next(100000, 999999).ToString();
        }
        while (await _db.Lobbies.AnyAsync(l => l.Id == code && l.Status != LobbyStatus.Inactive));

        return code;
    }

    private async Task<LobbyResponse> BuildResponseAsync(Lobby lobby)
    {

        if (!_db.Entry(lobby).Collection(l => l.Members).IsLoaded)
        {
            await _db.Entry(lobby).Collection(l => l.Members).Query()
                .Include(m => m.User).LoadAsync();
        }

        return new LobbyResponse
        {
            LobbyCode     = lobby.Id,
            SessionId     = lobby.SessionId,
            RelayJoinCode = lobby.RelayJoinCode ?? string.Empty,
            SelectedMap   = lobby.SelectedMap,
            Status        = lobby.Status.ToString(),
            MaxPlayers    = lobby.MaxPlayers,
            Members       = lobby.Members.Select(m => new LobbyMemberDto
            {
                UserId   = m.UserId,
                Username = m.User?.FullName ?? string.Empty,
                IsHost   = m.UserId == lobby.HostUserId,
                JoinedAt = m.JoinedAt,
            }).ToList(),
        };
    }
}

