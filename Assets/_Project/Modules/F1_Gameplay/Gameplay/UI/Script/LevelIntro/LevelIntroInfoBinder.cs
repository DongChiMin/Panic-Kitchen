using System.Collections.Generic;
using PanicKitchen.Item;
using TMPro;
using UnityEngine;

namespace PanicKitchen.UI
{
    /// <summary>
    /// Điền tên level + mô tả món cần làm vào panel intro từ LevelSO đang chọn
    /// (trước đây là text cứng "Burger / Combien bun…" cho mọi level).
    /// </summary>
    public class LevelIntroInfoBinder : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _description;
        [Tooltip("Level dùng khi không có session (debug flow).")]
        [SerializeField] private LevelSO _fallbackLevel;

        private void Start()
        {
            LevelSO level = GameplayLevelSelection.Resolve(_fallbackLevel);
            if (level == null) return;

            if (_title != null)
            {
                string world = level.world != null && !string.IsNullOrWhiteSpace(level.world.worldName) ? level.world.worldName : null;
                _title.text = world != null && !level.isTutorial ? $"{world}  •  {level.levelName}" : level.levelName;
            }

            if (_description != null)
            {
                _description.text = level.isTutorial
                    ? "Learn the basics: grab ingredients, chop, cook, plate and deliver!"
                    : BuildRecipeDescription(level);
            }
        }

        private static string BuildRecipeDescription(LevelSO level)
        {
            var names = new List<string>();
            foreach (DishSO dish in level.availableRecipes)
            {
                if (dish != null && !string.IsNullOrWhiteSpace(dish.DishName)) names.Add(dish.DishName);
            }

            string menu = names.Count > 0 ? string.Join(", ", names) : "everything on the menu";
            return $"Serve {menu}.\nBeat the clock!";
        }
    }
}
