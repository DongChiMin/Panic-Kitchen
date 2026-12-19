using System;
using System.Collections.Generic;
using System.IO;
using PanicKitchen.Item;
using PanicKitchen.Menu.Data;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Menu.EditorTools
{
    /// <summary>
    /// Xuất bảng level cho backend (_Server/src/GameBackend.API/level-catalog.json): server tự tính sao và mở khoá theo bảng này.
    /// Chạy lại mỗi khi thêm/bớt level hoặc đổi mốc sao, thứ tự, thời lượng — rồi build lại container API.
    /// </summary>
    internal static class LevelCatalogExporter
    {
        private const string DatabasePath = "Assets/_Menu/Modules/F3_Data/Level/LevelDatabase.asset";
        private const string OutputPath = "_Server/src/GameBackend.API/level-catalog.json";

        [Serializable]
        private sealed class Thresholds
        {
            public int oneStar;
            public int twoStar;
            public int threeStar;
        }

        [Serializable]
        private sealed class Level
        {
            public string id;
            public int order;
            public int duration;
            public List<Thresholds> thresholds = new List<Thresholds>();
        }

        [Serializable]
        private sealed class Catalog
        {
            public List<Level> levels = new List<Level>();
        }

        [MenuItem("Panic Kitchen/Export Level Catalog")]
        private static void Export()
        {
            var database = AssetDatabase.LoadAssetAtPath<LevelDatabaseSO>(DatabasePath);
            if (database == null)
            {
                Debug.LogError($"[LevelCatalog] Không tìm thấy {DatabasePath}");
                return;
            }

            var catalog = new Catalog();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int c = 0; c < database.ChapterCount; c++)
            {
                foreach (LevelSO level in database.GetChapter(c).Levels)
                {
                    // Level debug / chưa có layout không gửi kết quả lên backend.
                    if (level == null || level.isDebug || level.levelPrefab == null) continue;
                    if (string.IsNullOrWhiteSpace(level.ID) || !ids.Add(level.ID))
                    {
                        Debug.LogError($"[LevelCatalog] Level '{level.name}' thiếu ID hoặc trùng ID — chưa xuất file.", level);
                        return;
                    }

                    var entry = new Level
                    {
                        id = level.ID,
                        order = level.isTutorial ? 0 : Mathf.Max(1, level.unlockOrder),
                        duration = Mathf.RoundToInt(level.levelDuration),
                    };
                    for (int players = 1; players <= 4; players++)
                    {
                        int[] stars = level.GetStarThresholds(players);
                        entry.thresholds.Add(new Thresholds { oneStar = stars[0], twoStar = stars[1], threeStar = stars[2] });
                    }
                    catalog.levels.Add(entry);
                }
            }

            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputPath));
            File.WriteAllText(path, JsonUtility.ToJson(catalog, true) + "\n");
            Debug.Log($"[LevelCatalog] Đã xuất {catalog.levels.Count} level → {path}");
        }
    }
}
