using System;
using System.Collections.Generic;
using PanicKitchen.Item;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    [Serializable]
    public sealed class LevelChapter
    {
        [SerializeField] private string chapterName = "CHAPTER 1";
        [SerializeField] private List<LevelSO> levels = new List<LevelSO>();

        public string ChapterName => chapterName;
        public IReadOnlyList<LevelSO> Levels => levels;
    }

    [CreateAssetMenu(fileName = "LevelDatabase", menuName = "PanicKitchen/Menu/Level Database")]
    public sealed class LevelDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<LevelChapter> chapters = new List<LevelChapter>();

        public int ChapterCount => chapters.Count;

        public LevelChapter GetChapter(int index)
        {
            return index >= 0 && index < chapters.Count ? chapters[index] : null;
        }

        public LevelSO FindLevel(string levelName)
        {
            if (string.IsNullOrWhiteSpace(levelName)) return null;

            foreach (LevelChapter chapter in chapters)
            {
                if (chapter == null) continue;
                foreach (LevelSO level in chapter.Levels)
                {
                    if (level != null &&
                        (string.Equals(level.levelName, levelName, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(level.name, levelName, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals($"Level {Mathf.Max(1, level.unlockOrder)}", levelName, StringComparison.OrdinalIgnoreCase)))
                    {
                        return level;
                    }
                }
            }

            return null;
        }
    }
}
