using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GameBackend.API.Controllers;

/// <summary>
/// Tổng sao = tổng sao tốt nhất của từng stage, tính thẳng từ lịch sử UserProgress
/// (cùng nguồn với danh sách level ở client) — không dựa vào cột User.TotalStars vì cột này có thể lệch dữ liệu cũ.
/// </summary>
internal static class StarTotals
{
    public static async Task<Dictionary<Guid, int>> ForAllUsersAsync(GameDbContext context)
    {
        var bests = await context.UserProgresses.AsNoTracking()
            .GroupBy(p => new { p.UserId, p.StageId })
            .Select(g => new { g.Key.UserId, Best = g.Max(p => p.StarCollected) })
            .ToListAsync();

        return bests
            .GroupBy(b => b.UserId)
            .ToDictionary(g => g.Key, g => g.Sum(b => b.Best));
    }

    public static async Task<int> ForUserAsync(GameDbContext context, Guid userId)
    {
        var bests = await context.UserProgresses.AsNoTracking()
            .Where(p => p.UserId == userId)
            .GroupBy(p => p.StageId)
            .Select(g => g.Max(p => p.StarCollected))
            .ToListAsync();
        return bests.Sum();
    }
}
