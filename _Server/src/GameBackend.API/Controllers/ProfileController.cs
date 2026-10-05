using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using GameBackend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GameBackend.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly GameDbContext _context;
    private readonly Cloudinary _cloudinary;

    public ProfileController(GameDbContext context, Cloudinary cloudinary)
    {
        _context = context;
        _cloudinary = cloudinary;
    }

    private Guid? GetUserId()
    {
        var idString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idString, out var id) ? id : null;
    }

    // GET /api/profile
    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound("User not found");

        return Ok(new
        {
            FullName = user.FullName ?? user.Email.Split('@')[0],
            user.Email,
            user.AvatarUrl,
            user.Description,
            MaxStage = user.MaxStage,
            TotalPlayed = user.TotalPlayed,
            TotalStars = user.TotalStars,
            HasPassword = !string.IsNullOrEmpty(user.PasswordHash),
            IsGoogleAccount = !string.IsNullOrEmpty(user.GoogleUid)
        });
    }

    /// <summary>
    /// Cập nhật profile. Có thể gửi kèm file ảnh avatar (multipart/form-data).
    /// Nếu không có file ảnh, gửi JSON bình thường.
    /// Fields: FullName (string), Description (string), Avatar (file, optional)
    /// </summary>
    [HttpPut]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateProfile(
        [FromForm] string? fullName,
        [FromForm] string? description,
        IFormFile? avatar)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(fullName))
            user.FullName = fullName;

        // Cho phép description rỗng (user muốn xoá mô tả)
        if (description != null)
            user.Description = description;

        // Upload avatar lên Cloudinary nếu có file
        if (avatar != null && avatar.Length > 0)
        {
            // Chỉ cho phép ảnh
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
            if (!allowedTypes.Contains(avatar.ContentType.ToLower()))
                return BadRequest(new { message = "Only image files are allowed (jpg, png, webp, gif)" });

            if (avatar.Length > 5 * 1024 * 1024) // 5MB limit
                return BadRequest(new { message = "Avatar file size must be under 5MB" });

            using var stream = avatar.OpenReadStream();
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(avatar.FileName, stream),
                PublicId = $"panic-kitchen/avatars/{userId}",  // Mỗi user 1 slot, tự ghi đè ảnh cũ
                Overwrite = true,
                Transformation = new Transformation()
                    .Width(256).Height(256).Crop("fill").Gravity("face") // Crop vuông, ưu tiên khuôn mặt
            };

            var uploadResult = await _cloudinary.UploadAsync(uploadParams);
            if (uploadResult.Error != null)
                return StatusCode(500, new { message = $"Image upload failed: {uploadResult.Error.Message}" });

            user.AvatarUrl = uploadResult.SecureUrl.ToString();
        }

        await _context.SaveChangesAsync();
        return Ok(new
        {
            message = "Profile updated successfully",
            AvatarUrl = user.AvatarUrl  // Trả về URL mới để Unity cập nhật ngay
        });
    }

    // POST /api/profile/change-password
    public class ChangePasswordRequest
    {
        public string OldPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    [HttpPost("change-password")]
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

    // POST /api/profile/game-result
    public class GameResultRequest
    {
        public int StarsEarned { get; set; }  // Số sao đạt được (0-3)
        public int StageReached { get; set; } // Màn vừa chơi
    }

    [HttpPost("game-result")]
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
