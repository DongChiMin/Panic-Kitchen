using System;
using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Item
{
    /// <summary>
    /// Bảng "bộ nguyên liệu trên đĩa → prefab plated" (visual only, không ảnh hưởng logic công thức).
    /// Mỗi stage là một tập (ingredient + state) KHÔNG phụ thuộc thứ tự bỏ vào.
    /// </summary>
    [CreateAssetMenu(fileName = "New_PlatedVisualSet", menuName = "PanicKitchen/Plated Visual Set")]
    public class PlatedVisualSetSO : ScriptableObject
    {
        [Serializable]
        public class PlatedStage
        {
            public string label;
            public List<IngredientRequirement> set = new List<IngredientRequirement>();
            [Tooltip("Prefab local (Dish + LocalPoolableObject) bọc visual plated của asset pack.")]
            public Dish visual;
        }

        public List<PlatedStage> stages = new List<PlatedStage>();

        public PlatedStage Resolve(List<IngredientRequirement> current) => PlatedVisualResolver.Resolve(this, current);
    }

    public static class PlatedVisualResolver
    {
        /// <summary>
        /// Chọn stage khớp chính xác tập hiện tại; nếu không có thì stage lớn nhất là tập con của tập hiện tại.
        /// Trả về null nếu không stage nào dùng được.
        /// </summary>
        public static PlatedVisualSetSO.PlatedStage Resolve(PlatedVisualSetSO set, List<IngredientRequirement> current)
        {
            if (set == null || current == null || current.Count == 0) return null;

            PlatedVisualSetSO.PlatedStage best = null;
            foreach (PlatedVisualSetSO.PlatedStage stage in set.stages)
            {
                if (stage == null || stage.visual == null || stage.set == null || stage.set.Count == 0) continue;
                if (!IsSubset(stage.set, current)) continue;
                if (stage.set.Count == current.Count) return stage;
                if (best == null || stage.set.Count > best.set.Count) best = stage;
            }
            return best;
        }

        /// <summary>true nếu mọi phần tử của sub đều có trong full (so sánh ingredient + state, bỏ qua thứ tự).</summary>
        public static bool IsSubset(List<IngredientRequirement> sub, List<IngredientRequirement> full)
        {
            foreach (IngredientRequirement s in sub)
            {
                bool found = false;
                foreach (IngredientRequirement f in full)
                {
                    if (f.ingredient == s.ingredient && f.requiredState == s.requiredState) { found = true; break; }
                }
                if (!found) return false;
            }
            return true;
        }
    }
}
