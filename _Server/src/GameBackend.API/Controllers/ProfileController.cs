using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using GameBackend.API.Constants;
using GameBackend.Application.Interfaces;
using GameBackend.Domain.Entities;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GameBackend.API.Controllers;

[ApiController]
[Route(ApiRoutes.Profile.Controller)]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly GameDbContext _context;
    private readonly Cloudinary _cloudinary;
    private readonly IPresenceTracker _tracker;

    public ProfileController(GameDbContext context, Cloudinary cloudinary, IPresenceTracker tracker)
    {
        _context = context;
        _cloudinary = cloudinary;
        _tracker = tracker;
    }

    private Guid? GetUserId()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idString, out var id) ? id : null;
    }

    // GET /api/profile/{id?}
    [HttpGet("{id?}")]
    public async Task<IActionResult> GetProfile(Guid? id)
    {
        var requestUserId = GetUserId();
        var targetId = id ?? requestUserId;
        if (targetId == null) return Unauthorized();

        var user = await _context.Users
            .Include(u => u.UserProgresses)
            .FirstOrDefaultAsync(u => u.Id == targetId);
            
        if (user == null) return NotFound("User not found");

        string relationship = "Self";
        if (requestUserId != null && targetId != requestUserId)
        {
            bool isFriend = await _context.Friends.AnyAsync(f => 
                (f.UserId1 == requestUserId && f.UserId2 == targetId) || 
                (f.UserId1 == targetId && f.UserId2 == requestUserId));
            if (isFriend) relationship = "Friend";
            else
            {
                bool requestSent = await _context.FriendRequests.AnyAsync(r =>
                    r.SenderId == requestUserId && r.ReceiverId == targetId &&
                    r.Status == FriendRequestStatus.Pending);
                relationship = requestSent ? "RequestSent" : "Stranger";
            }
        }

        var presence = await _tracker.GetPresence(targetId.Value.ToString());
        string status = presence == null ? "Offline" : presence.Status.ToString();
        // Chưa kết bạn thì không lộ trạng thái online.
        if (relationship == "Stranger" || relationship == "RequestSent") status = "Hidden";

        return Ok(new
        {
            Status = status,
            FullName = user.FullName ?? user.Email.Split('@')[0],
            user.AvatarUrl,
            user.Description,
            MaxStage = user.MaxStage,
            TotalPlayed = user.TotalPlayed,
            TotalStars = user.TotalStars,
            Progresses = user.UserProgresses.Select(p => new
            {
                p.StageId,
                p.Score,
                p.StarCollected,
                p.PlayTime,
                p.PlayedAt
            }),
            Relationship = relationship
        });
    }

    public class UpdateProfileRequest
    {
        public string? FullName { get; set; }
        public string? Description { get; set; }
    }

    // PUT /api/profile  — cập nhật text (FullName, Description)
    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.FullName))
            user.FullName = request.FullName;

        if (request.Description != null)
            user.Description = request.Description;

        await _context.SaveChangesAsync();
        return Ok(new { message = "Profile updated successfully" });
    }

    // POST /api/profile/avatar  — upload ảnh avatar lên Cloudinary
    [HttpPost(ApiRoutes.Profile.Avatar)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateAvatar(IFormFile avatar)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        if (avatar == null || avatar.Length == 0)
            return BadRequest(new { message = "No file provided" });

        var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp"};
        if (!allowedTypes.Contains(avatar.ContentType.ToLower()))
            return BadRequest(new { message = "Only image files are allowed (jpg, png, webp)" });

        if (avatar.Length > 5 * 1024 * 1024)
            return BadRequest(new { message = "Avatar file size must be under 5MB" });

        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound();

        using var stream = avatar.OpenReadStream();
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(avatar.FileName, stream),
            PublicId = $"panic-kitchen/avatars/{userId}",
            Overwrite = true,
            Transformation = new Transformation()
                .Width(256).Height(256).Crop("fill").Gravity("face")
        };

        var uploadResult = await _cloudinary.UploadAsync(uploadParams);
        if (uploadResult.Error != null)
            return StatusCode(500, new { message = $"Image upload failed: {uploadResult.Error.Message}" });

        user.AvatarUrl = uploadResult.SecureUrl.ToString();
        await _context.SaveChangesAsync();

        return Ok(new { message = "Avatar updated successfully", AvatarUrl = user.AvatarUrl });
    }


    // POST /api/profile/change-password
    public class ChangePasswordRequest
    {
        public string OldPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    [HttpPost(ApiRoutes.Profile.ChangePassword)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound();

        // Tài khoản Google thuần túy không có password → ẩn nút này ở UI
        if (string.IsNullOrEmpty(user.PasswordHash))
            return BadRequest(new { message = "Google-only account has no password to change." });

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            return BadRequest(new { message = "New password must be at least 6 characters" });

        if (!BCrypt.Net.BCrypt.Verify(request.OldPassword, user.PasswordHash))
            return BadRequest(new { message = "Incorrect old password" });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await _context.SaveChangesAsync();
        return Ok(new { message = "Password changed successfully" });
    }

}
