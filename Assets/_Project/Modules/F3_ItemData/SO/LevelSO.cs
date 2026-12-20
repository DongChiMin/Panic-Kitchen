using System.Collections.Generic;
using System;
using UnityEngine;

namespace PanicKitchen.Item
{
    [CreateAssetMenu(fileName = "New_Level", menuName = "PanicKitchen/Level")]
    public class LevelSO : ScriptableObject
    {
        public string ID;
        public string levelName;
        public float levelDuration = 180f;
        public bool PlateBeDirty = false;

        [Tooltip("Số đĩa sạch xếp sẵn trong PlateStation khi level bắt đầu (0 = bệ trống, đĩa chỉ về sau khi giao món).")]
        [Min(0)] public int plateStationStock = 0;

        [Tooltip("Level dùng để test mechanic: mặc định ẩn trong Level Select, chỉ hiện sau khi bấm UNLOCK ALL (DEBUG) (Editor / Development Build).")]
        public bool isDebug = false;

        [Tooltip("Level hướng dẫn: bật TutorialDirector (prompt từng bước) khi vào level này.")]
        public bool isTutorial = false;

        [Tooltip("World (theme) chứa level này. Null = level không theo theme.")]
        public WorldSO world;

        [Header("Level Layout")]
        [Tooltip("Prefab chứa toàn bộ layout map (stations, spawn points...). Server instantiate prefab này khi vào scene, client nhận spawn theo network.")]
        public GameObject levelPrefab;

        [Tooltip("Số nhân vật tối thiểu của level (vd. bếp chia 2 khu = 2). Phòng ít người hơn thì người chơi được điều khiển " +
                 "thêm nhân vật (cùng skin), nhấn Tab để đổi. Vị trí spawn lấy từ PlayerSpawnPoint 0..3 trong layout.")]
        [Range(1, 4)] public int requiredPlayers = 1;

        [Header("Lobby Display")]
        public Sprite thumbnail;
        public int oneStarScore = 100;
        public int twoStarScore = 100;
        public int threeStarScore = 100;
        public int unlockOrder = 1;

        /// <summary>Hệ số mốc sao mặc định theo số người chơi 1..4 (thêm người không nhân đôi năng suất nên tăng chậm dần).</summary>
        public static readonly float[] DefaultStarScaling = { 1f, 1.5f, 1.9f, 2.2f };

        [Header("Mốc sao theo số người chơi")]
        [Tooltip("Tắt = dùng hệ số chung 1 / 1.5 / 1.9 / 2.2 cho 1–4 người. Bật = dùng 4 hệ số riêng bên dưới.")]
        public bool overrideStarScaling;
        [Tooltip("Hệ số nhân mốc sao cho 1, 2, 3, 4 người chơi (phần tử 0 = 1 người).")]
        public float[] starScaling = { 1f, 1.5f, 1.9f, 2.2f };

        /// <summary>Hệ số nhân mốc sao cho <paramref name="playerCount"/> người chơi thật (không tính nhân vật phụ).</summary>
        public float GetStarScale(int playerCount)
        {
            float[] table = overrideStarScaling && starScaling != null && starScaling.Length > 0 ? starScaling : DefaultStarScaling;
            int index = Mathf.Clamp(playerCount, 1, table.Length) - 1;
            return Mathf.Max(0.1f, table[index]);
        }

        /// <summary>
        /// Mốc 1/2/3 sao cho <paramref name="playerCount"/> người chơi thật. Chơi một mình level cần nhiều người
        /// (điều khiển nhiều nhân vật) vẫn là 1 người → mốc gốc. Mốc đã nhân được làm tròn bội số 10.
        /// </summary>
        public int[] GetStarThresholds(int playerCount)
        {
            float scale = GetStarScale(playerCount);
            return new[] { ScaleScore(oneStarScore, scale), ScaleScore(twoStarScore, scale), ScaleScore(threeStarScore, scale) };
        }

        /// <summary>Số sao (0–3) đạt được với tổng điểm <paramref name="total"/>.</summary>
        public int CountStars(int total, int playerCount)
        {
            int[] thresholds = GetStarThresholds(playerCount);
            if (total >= thresholds[2]) return 3;
            if (total >= thresholds[1]) return 2;
            if (total >= thresholds[0]) return 1;
            return 0;
        }

        private static int ScaleScore(int score, float scale)
        {
            if (Mathf.Approximately(scale, 1f)) return score; // giữ nguyên mốc gốc đã thiết kế
            return Mathf.RoundToInt(score * scale / 10f) * 10;
        }

        [Header("Danh sách công thức ĐƯỢC PHÉP làm trong Level này")]
        public List<DishSO> availableRecipes;

        [Header("Order Spawn Settings")]
        [SerializeField] public int MaxConcurrentOrders = 3;
    }

    public static class GameplayLevelSelection
    {
        private static LevelSO _preparedLevel;

        public static bool Prepare(LevelSO level, string mapId)
        {
            if (level == null || string.IsNullOrWhiteSpace(mapId)) return false;
            bool matches = string.Equals(level.ID, mapId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(level.levelName, mapId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(level.name, mapId, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals($"Level {Mathf.Max(1, level.unlockOrder)}", mapId, StringComparison.OrdinalIgnoreCase);
            if (matches) _preparedLevel = level;
            return matches;
        }

        public static LevelSO Resolve(LevelSO fallback)
        {
            return _preparedLevel != null ? _preparedLevel : fallback;
        }

        public static void Clear() => _preparedLevel = null;
    }
}
