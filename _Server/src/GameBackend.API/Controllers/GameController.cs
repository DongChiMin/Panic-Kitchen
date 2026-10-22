using GameBackend.API.Constants;
using GameBackend.Domain.Entities;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Game.Controller)]
[Authorize]
public class GameController : ControllerBase
{
    private readonly GameDbContext _context;

    public GameController(GameDbContext context)
    {
        _context = context;
    }

    private Guid? GetUserId()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idString, out var id) ? id : null;
    }

    public class GameResultRequest
    {
        public Guid UserId { get; set; }

        public string StageId { get; set; } = string.Empty;

        public int Score { get; set; }

        public int StarCollected { get; set; }

        public int PlayTime { get; set; }
    }

    /// <summary>
    /// POST api/game/result
    /// Lưu kết quả 1 lượt chơi vào UserProgress (lịch sử).
    /// Đồng thời tăng TotalPlayed của User lên 1.
    /// Chỉ gọi khi màn chơi kết thúc hoàn toàn (không gọi khi pause / thoát giữa chừng).
    /// </summary>
    [HttpPost(ApiRoutes.Game.Result)]
    public async Task<IActionResult> SubmitGameResult([FromBody] GameResultRequest request)
    {
        var tokenUserId = GetUserId();
        if (tokenUserId == null) return Unauthorized();

        // Đảm bảo userId trong body khớp token (hoặc là admin) – bảo vệ chống giả mạo
        if (tokenUserId.Value != request.UserId)
            return Forbid();

        // Validate
        if (request.StarCollected < 0 || request.StarCollected > 3)
            return BadRequest(new { message = "StarCollected must be between 0 and 3." });

        if (string.IsNullOrWhiteSpace(request.StageId))
            return BadRequest(new { message = "StageId is required." });

        var user = await _context.Users.FindAsync(request.UserId);
        if (user == null) return NotFound(new { message = "User not found." });

        var stageExists = await _context.Stages.AnyAsync(s => s.Id == request.StageId);
        if (!stageExists)
            return NotFound(new { message = $"Stage '{request.StageId}' not found." });

        // Lưu bản ghi lịch sử (mỗi lượt chơi = 1 dòng)
        var progress = new UserProgress
        {
            UserId        = request.UserId,
            StageId       = request.StageId,
            Score         = request.Score,
            StarCollected = request.StarCollected,
            PlayTime      = request.PlayTime,
            PlayedAt      = DateTime.UtcNow,
        };
        _context.UserProgresses.Add(progress);

        // Tăng TotalPlayed
        user.TotalPlayed++;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message      = "Game result saved.",
            progressId   = progress.Id,
            totalPlayed  = user.TotalPlayed,
        });
    }

    [HttpGet(ApiRoutes.Game.Progress)]
    public async Task<IActionResult> GetMyProgress()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();
        var bestRecords = await _context.UserProgresses
            .Where(p => p.UserId == userId.Value)
            .Include(p => p.Stage)
            .ToListAsync();

        var result = bestRecords
            .GroupBy(p => p.StageId)
            .Select(g =>
            {
                var best = g
                    .OrderByDescending(p => p.StarCollected)
                    .ThenByDescending(p => p.Score)
                    .First();

                return new
                {
                    stageId       = best.StageId,
                    level         = best.Stage.Level,
                    stageNumber   = best.Stage.StageNumber,
                    bestScore     = best.Score,
                    bestStar      = best.StarCollected,
                    bestPlayTime  = best.PlayTime,
                    playedAt      = best.PlayedAt,
                    totalAttempts = g.Count(),
                };
            })
            .OrderBy(r => r.stageId)
            .ToList();

        return Ok(result);
    }
}
