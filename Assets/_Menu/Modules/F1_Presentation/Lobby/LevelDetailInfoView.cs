using System.Collections.Generic;
using PanicKitchen.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>
    /// Khối thông tin nhanh của một level (thời gian, số người, đĩa bẩn, số đơn + icon món ăn).
    /// Dùng chung cho khung chi tiết ở bảng chọn level và HUD lobby.
    /// </summary>
    public sealed class LevelDetailInfoView : MonoBehaviour
    {
        [Tooltip("Các dòng TIME / PLAYERS / PLATES / ORDERS.")]
        [SerializeField] private TMP_Text infoText;
        [Tooltip("Hàng chứa các icon món ăn (được tạo từ recipeIconPrefab).")]
        [SerializeField] private Transform recipeContainer;
        [SerializeField] private Image recipeIconPrefab;
        [Tooltip("Cả dòng RECIPES (nhãn + hàng icon); ẩn khi level không có món. Bỏ trống = chỉ ẩn recipeContainer.")]
        [SerializeField] private GameObject recipeRow;

        private readonly List<Image> _recipeIcons = new List<Image>();

        public void Bind(LevelSO level)
        {
            if (infoText != null)
                infoText.text = level == null ? string.Empty : BuildInfo(level);
            ShowRecipes(level);
        }

        public static string BuildInfo(LevelSO level)
        {
            int seconds = Mathf.Max(0, Mathf.RoundToInt(level.levelDuration));
            string time = $"{seconds / 60}:{seconds % 60:00}";
            string players = level.requiredPlayers > 1 ? $"{level.requiredPlayers} - 4" : "1 - 4";
            string plates = level.PlateBeDirty ? "NEED WASHING" : "ALWAYS CLEAN";
            string orders = $"UP TO {Mathf.Max(1, level.MaxConcurrentOrders)}";

            var lines = new System.Text.StringBuilder();
            AppendRow(lines, "TIME", time);
            AppendRow(lines, "PLAYERS", players);
            AppendRow(lines, "PLATES", plates);
            AppendRow(lines, "ORDERS", orders);
            return lines.ToString().TrimEnd();
        }

        private static void AppendRow(System.Text.StringBuilder lines, string label, string value)
        {
            lines.Append("<color=#8A6A4A>").Append(label).Append("</color><pos=42%><b><color=#6B3F22>").Append(value).AppendLine("</color></b>");
        }

        private void ShowRecipes(LevelSO level)
        {
            if (recipeContainer == null || recipeIconPrefab == null) return;

            var recipes = level != null ? level.availableRecipes : null;
            int count = recipes != null ? recipes.Count : 0;
            _recipeIcons.RemoveAll(icon => icon == null);
            while (_recipeIcons.Count < count)
                _recipeIcons.Add(Instantiate(recipeIconPrefab, recipeContainer));

            int shown = 0;
            for (int i = 0; i < _recipeIcons.Count; i++)
            {
                Sprite icon = i < count && recipes[i] != null ? recipes[i].DishIcon : null;
                _recipeIcons[i].gameObject.SetActive(icon != null);
                if (icon == null) continue;
                _recipeIcons[i].sprite = icon;
                shown++;
            }

            (recipeRow != null ? recipeRow : recipeContainer.gameObject).SetActive(shown > 0);
        }
    }
}
