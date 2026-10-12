using GameBackend.API.Constants;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        public int StarsEarned { get; set; }  // Số sao đạt được (0-3)
        public int StageReached { get; set; } // Màn vừa chơi
    }

    [HttpPost(ApiRoutes.Game.Result)]
    public async Task<IActionResult> SubmitGameResult([FromBody] GameResultRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound();

        if (request.StarsEarned < 0 || request.StarsEarned > 3)
            return BadRequest(new { message = "StarsEarned must be between 0 and 3" });

        user.TotalPlayed++;
        user.TotalStars += request.StarsEarned;

        if (request.StageReached > user.MaxStage)
            user.MaxStage = request.StageReached;

        await _context.SaveChangesAsync();
        return Ok(new
        {
            message = "Game result saved",
            TotalPlayed = user.TotalPlayed,
            TotalStars = user.TotalStars,
            MaxStage = user.MaxStage
        });
    }
}
