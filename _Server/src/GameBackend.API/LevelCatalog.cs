using System.Text.Json;

namespace GameBackend.API;

/// <summary>
/// Bảng level mà server tin cậy (thứ tự mở khoá, mốc sao theo số người, thời lượng) — client không được tự khai.
/// File level-catalog.json do Unity xuất từ LevelSO: menu "Panic Kitchen/Export Level Catalog".
/// </summary>
public sealed class LevelCatalog
{
    public sealed record StarThresholds(int OneStar, int TwoStar, int ThreeStar);

    /// <param name="Order">Thứ tự mở khoá; 0 = tutorial (không tham gia mở khoá).</param>
    /// <param name="Thresholds">Mốc sao cho 1, 2, 3, 4 người chơi.</param>
    public sealed record Level(string Id, int Order, int Duration, StarThresholds[] Thresholds)
    {
        public StarThresholds ThresholdsFor(int playerCount) =>
            Thresholds[Math.Clamp(playerCount, 1, Thresholds.Length) - 1];

        public int CountStars(int score, int playerCount)
        {
            var t = ThresholdsFor(playerCount);
            if (score >= t.ThreeStar) return 3;
            if (score >= t.TwoStar) return 2;
            return score >= t.OneStar ? 1 : 0;
        }
    }

    private sealed record Document(Level[] Levels);

    private readonly Dictionary<string, Level> _levels;

    private LevelCatalog(Dictionary<string, Level> levels) => _levels = levels;

    public static LevelCatalog Load(string path)
    {
        var document = JsonSerializer.Deserialize<Document>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (document?.Levels is not { Length: > 0 } || document.Levels.Any(l => l.Thresholds is not { Length: > 0 }))
            throw new InvalidOperationException($"Level catalog '{path}' is empty or invalid.");
        return new LevelCatalog(document.Levels.ToDictionary(l => l.Id, StringComparer.Ordinal));
    }

    public Level? Find(string id) => _levels.GetValueOrDefault(id);

    /// <summary>Thứ tự mở khoá của level; 0 nếu không có trong bảng.</summary>
    public int OrderOf(string id) => _levels.TryGetValue(id, out var level) ? level.Order : 0;
}
