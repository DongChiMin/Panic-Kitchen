using GameBackend.API.Constants;
using GameBackend.Application.DTOs.Lobby;
using GameBackend.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Lobby.Controller)]
[Authorize]
public class LobbyController : ControllerBase
{

    private readonly ILobbyService _lobbyService;
    public LobbyController(ILobbyService lobbyService)
    {
        _lobbyService = lobbyService;
    }

    private Guid? GetUserId()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idString, out var id) ? id : null;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLobbyRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        try
        {
            var result = await _lobbyService.CreateLobbyAsync(userId.Value, request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Lobby.Join)]
    public async Task<IActionResult> Join([FromBody] JoinLobbyRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        try
        {
            var result = await _lobbyService.JoinLobbyAsync(userId.Value, request.LobbyCode);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost(ApiRoutes.Lobby.Leave)]
    public async Task<IActionResult> Leave([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        await _lobbyService.LeaveLobbyAsync(userId.Value, code);
        return Ok();
    }

    [HttpPost(ApiRoutes.Lobby.Close)]
    public async Task<IActionResult> Close([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        await _lobbyService.CloseLobbyAsync(userId.Value, code);
        return Ok();
    }

    [HttpPost(ApiRoutes.Lobby.Heartbeat)]
    public async Task<IActionResult> Heartbeat([FromRoute] string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        await _lobbyService.HeartbeatAsync(userId.Value, code);
        return Ok();
    }

    [HttpPut(ApiRoutes.Lobby.Map)]
    public async Task<IActionResult> SetMap([FromRoute] string code, [FromBody] SetMapRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        try
        {
            await _lobbyService.SetMapAsync(userId.Value, code, request.SelectedMap);
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpGet(ApiRoutes.Lobby.Get)]
    public async Task<IActionResult> Get([FromRoute] string code)
    {
        var result = await _lobbyService.GetLobbyAsync(code);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet(ApiRoutes.Lobby.Current)]
    public async Task<IActionResult> GetCurrent()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var result = await _lobbyService.GetCurrentLobbyByUserAsync(userId.Value);
        return result == null ? NotFound() : Ok(result);
    }


}

