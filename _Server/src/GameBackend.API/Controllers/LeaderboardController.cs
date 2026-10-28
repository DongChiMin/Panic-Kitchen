using GameBackend.API.Constants;
using GameBackend.Application.DTOs.Leaderboard;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Leaderboard.Controller)]
[Authorize]
public class LeaderboardController : ControllerBase
{
    private readonly GameDbContext _context;

    public LeaderboardController(GameDbContext context)
    {
        _context = context;
    }

    [HttpGet("{x:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<List<TopPlayerDto>>> GetTopPlayers(int x)
    {
        if (x <= 0) return BadRequest(new { message = "x must be greater than zero" });

        var players = await _context.Users.AsNoTracking()
            .Where(user => user.IsActive)
            .OrderByDescending(user => user.TotalStars)
            .ThenByDescending(user => user.MaxStage)
            .ThenBy(user => (user.FullName ?? user.Email).ToLower())
            .ThenBy(user => user.Id)
            .Take(x)
            .Select(user => new
            {
                UserId = user.Id,
                user.FullName,
                user.Email,
                AvatarUrl = user.AvatarUrl,
                MaxStage = user.MaxStage,
                TotalStars = user.TotalStars
            })
            .ToListAsync();

        var result = new List<TopPlayerDto>(players.Count);
        for (int i = 0; i < players.Count; i++)
        {
            result.Add(new TopPlayerDto
            {
                Rank = i + 1,
                UserId = players[i].UserId,
                FullName = players[i].FullName ?? players[i].Email.Split('@')[0],
                AvatarUrl = players[i].AvatarUrl ?? string.Empty,
                MaxStage = players[i].MaxStage,
                TotalStars = players[i].TotalStars
            });
        }

        return Ok(result);
    }
}
