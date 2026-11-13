using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Item
{
    /// <summary>
    /// Theme của một world: dữ liệu visual dùng chung cho các level (không chứa logic gameplay).
    /// </summary>
    [CreateAssetMenu(fileName = "New_World", menuName = "PanicKitchen/World")]
    public class WorldSO : ScriptableObject
    {
        public string ID;
        public string worldName;
        public Sprite icon;

        [Header("Theme")]
        [Tooltip("Môi trường tĩnh (sàn, tường, trang trí) — thuần visual, không NetworkObject.")]
        public GameObject environmentPrefab;
        [Tooltip("Lớp trang trí sống động (khách ngồi bàn, NPC đi dạo, props...) — instantiate cục bộ mọi máy, độc lập với layout nên không mất khi tạo lại layout.")]
        public GameObject ambientPrefab;
        public AudioClip music;

        [Header("Plating")]
        [Tooltip("Bảng visual plated theo bộ nguyên liệu. Null = dùng Dish.RefreshVisual như cũ.")]
        public PlatedVisualSetSO platedVisualSet;

        [Header("Levels")]
        public List<LevelSO> levels = new List<LevelSO>();
    }
}
