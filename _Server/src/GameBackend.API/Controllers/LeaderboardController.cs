using GameBackend.API.Constants;
using GameBackend.Application.DTOs.Leaderboard;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Leaderboard.Controller)]
[Authorize]
public class LeaderboardController : ControllerBase
{
    private const int MaxTopPlayers = 100;
    private const string RankingCacheKey = "leaderboard:ranking";
    private static readonly TimeSpan RankingCacheDuration = TimeSpan.FromSeconds(15);

    private readonly GameDbContext _context;
    private readonly IMemoryCache _cache;

    public LeaderboardController(GameDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    private sealed record RankedPlayer(Guid Id, string? FullName, string Email, string? AvatarUrl, int MaxStage, int TotalStars);

    // Xếp hạng theo tổng sao tính từ lịch sử chơi (khớp danh sách level), không dùng cột User.TotalStars.
    private async Task<List<RankedPlayer>> GetRankingAsync()
    {
        if (_cache.TryGetValue(RankingCacheKey, out List<RankedPlayer>? cached) && cached != null)
            return cached;

        var stars = await StarTotals.ForAllUsersAsync(_context);
        var users = await _context.Users.AsNoTracking()
            .Where(user => user.IsActive)
            .Select(user => new { user.Id, user.FullName, user.Email, user.AvatarUrl, user.MaxStage })
            .ToListAsync();

        var ranked = users
            .Select(u => new RankedPlayer(u.Id, u.FullName, u.Email, u.AvatarUrl, u.MaxStage, stars.GetValueOrDefault(u.Id)))
            .OrderByDescending(u => u.TotalStars)
            .ThenByDescending(u => u.MaxStage)
            .ThenBy(u => (u.FullName ?? u.Email).ToLowerInvariant())
            .ThenBy(u => u.Id)
            .ToList();

        _cache.Set(RankingCacheKey, ranked, RankingCacheDuration);
        return ranked;
    }

    private static TopPlayerDto ToDto(RankedPlayer player, int rank) => new()
    {
        Rank = rank,
        UserId = player.Id,
        FullName = player.FullName ?? player.Email.Split('@')[0],
        AvatarUrl = player.AvatarUrl ?? string.Empty,
        MaxStage = player.MaxStage,
        TotalStars = player.TotalStars
    };

    [HttpGet("{x:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<List<TopPlayerDto>>> GetTopPlayers(int x)
    {
        if (x <= 0) return BadRequest(new { message = "x must be greater than zero" });

        int limit = Math.Min(x, MaxTopPlayers);
        var players = (await GetRankingAsync()).Take(limit).ToList();
        var result = new List<TopPlayerDto>(players.Count);
        for (int i = 0; i < players.Count; i++) result.Add(ToDto(players[i], i + 1));
        return Ok(result);
    }

    [HttpGet("me")]
    public async Task<ActionResult<TopPlayerDto>> GetMyRank()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var players = await GetRankingAsync();
        int index = players.FindIndex(player => player.Id == userId);
        if (index < 0) return NotFound();
        return Ok(ToDto(players[index], index + 1));
    }
}
