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
    private readonly LevelCatalog _levels;

    public GameController(GameDbContext context, LevelCatalog levels)
    {
        _context = context;
        _levels = levels;
    }

    private Guid? GetUserId()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idString, out var id) ? id : null;
    }

    public class GameResultRequest
    {
        public Guid UserId { get; set; }

        /// <summary>ID duy nhất của lượt chơi do client sinh: gửi lại (mất mạng, mất phản hồi) không bị ghi trùng.</summary>
        public Guid? ResultId { get; set; }

        public string StageId { get; set; } = string.Empty;

        public int Score { get; set; }

        /// <summary>Số người chơi của ván — chọn mốc sao trong LevelCatalog.</summary>
        public int PlayerCount { get; set; }
    }

    /// <summary>
    /// POST api/game/result
    /// Lưu kết quả 1 lượt chơi vào UserProgress (lịch sử) và tăng TotalPlayed của User lên 1.
    /// Số sao, thứ tự mở khoá, thời lượng lấy từ LevelCatalog của server — client chỉ gửi điểm và số người.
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

        if (string.IsNullOrWhiteSpace(request.StageId))
            return BadRequest(new { message = "StageId is required." });

        if (request.Score < 0)
            return BadRequest(new { message = "Score must not be negative." });

        var user = await _context.Users.FindAsync(request.UserId);
        if (user == null) return NotFound(new { message = "User not found." });

        var recorded = await FindRecordedAsync(request);
        if (recorded != null) return ResultResponse(user, recorded);

        // 422 (không phải 400): client giữ lại kết quả và gửi lại sau khi server được cập nhật bảng level.
        var level = _levels.Find(request.StageId);
        if (level == null)
            return UnprocessableEntity(new { message = $"Unknown stage '{request.StageId}'." });

        var stars = level.CountStars(request.Score, request.PlayerCount);

        var stage = await _context.Stages.FindAsync(level.Id);
        if (stage == null)
        {
            stage = new Stage { Id = level.Id, Level = 1 };
            _context.Stages.Add(stage);
        }
        var soloStars = level.ThresholdsFor(1);
        stage.StageNumber = level.Order;
        stage.Time        = level.Duration;
        stage.Star1Req    = soloStars.OneStar;
        stage.Star2Req    = soloStars.TwoStar;
        stage.Star3Req    = soloStars.ThreeStar;

        // TotalStars = tổng sao tốt nhất của từng stage (gồm cả lượt này).
        var bestPerStage = await _context.UserProgresses
            .Where(p => p.UserId == request.UserId)
            .GroupBy(p => p.StageId)
            .Select(g => new { StageId = g.Key, Best = g.Max(p => p.StarCollected) })
            .ToListAsync();
        var previousBest = bestPerStage.FirstOrDefault(b => b.StageId == level.Id)?.Best ?? 0;
        user.TotalStars = bestPerStage.Where(b => b.StageId != level.Id).Sum(b => b.Best)
                          + Math.Max(previousBest, stars);

        // Màn đang mở khóa cao nhất đã qua (>= 1 sao) thì mở màn kế, và mở tiếp qua mọi màn đã có sao từ trước
        // (vd được mời chơi màn cao hơn tiến trình). Sao ở màn chưa tới lượt không làm nhảy cóc qua màn chưa qua.
        var passedOrders = bestPerStage.Where(b => b.Best >= 1).Select(b => _levels.OrderOf(b.StageId)).ToHashSet();
        if (stars >= 1) passedOrders.Add(level.Order); // lượt này chưa lưu vào DB
        passedOrders.Remove(0); // tutorial / level không còn trong bảng
        while (passedOrders.Contains(user.MaxStage))
            user.MaxStage++;

        // Lưu bản ghi lịch sử (mỗi lượt chơi = 1 dòng)
        var progress = new UserProgress
        {
            UserId         = request.UserId,
            ClientResultId = request.ResultId,
            StageId        = level.Id,
            Score          = request.Score,
            StarCollected  = stars,
            PlayTime       = level.Duration,
            PlayedAt       = DateTime.UtcNow,
        };
        _context.UserProgresses.Add(progress);

        // Tăng TotalPlayed
        user.TotalPlayed++;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException) when (request.ResultId != null)
        {
            // Hai lần gửi cùng ResultId chạy song song: unique index chặn lần sau → trả kết quả của lần đã lưu.
            _context.ChangeTracker.Clear();
            var saved = await FindRecordedAsync(request);
            if (saved == null) throw;
            return ResultResponse((await _context.Users.FindAsync(request.UserId))!, saved);
        }

        return ResultResponse(user, progress);
    }

    private async Task<UserProgress?> FindRecordedAsync(GameResultRequest request) =>
        request.ResultId == null
            ? null
            : await _context.UserProgresses.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == request.UserId && p.ClientResultId == request.ResultId);

    private OkObjectResult ResultResponse(User user, UserProgress progress) => Ok(new
    {
        message       = "Game result saved.",
        progressId    = progress.Id,
        starCollected = progress.StarCollected,
        totalPlayed   = user.TotalPlayed,
        totalStars    = user.TotalStars,
        maxStage      = user.MaxStage,
    });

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
