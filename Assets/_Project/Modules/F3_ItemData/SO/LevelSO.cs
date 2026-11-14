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

        [Tooltip("Level dùng để test mechanic: chỉ hiện trong Level Select khi chạy trong Unity Editor.")]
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
