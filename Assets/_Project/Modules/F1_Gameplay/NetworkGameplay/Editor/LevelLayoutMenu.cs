// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Menu tiện dụng cho Phase 2. Toàn bộ logic nằm ở <see cref="LevelAnchorConverter"/> và
    /// <see cref="LevelLayoutValidator"/> — file này chỉ là lớp gọi.
    ///
    /// Luồng dùng: chọn layout prefab trong Project window → "Phân tích" để xem trước → "Convert".
    /// Sau đó "Kiểm tra tất cả" để chắc mọi anchor đều trỏ tới network prefab đã đăng ký.
    /// </summary>
    internal static class LevelLayoutMenu
    {
        private const string Root = "PanicKitchen/Level Layout/";

        [MenuItem(Root + "Phân tích layout đang chọn (dry-run)", false, 10)]
        private static void AnalyzeSelected()
        {
            GameObject layout = ResolveSelectedPrefab();
            if (layout == null) return;

            LevelAnchorConverter.Report report = LevelAnchorConverter.Analyze(layout);
            Debug.Log(report.ToText(), layout);
        }

        [MenuItem(Root + "Convert layout đang chọn", false, 11)]
        private static void ConvertSelected()
        {
            GameObject layout = ResolveSelectedPrefab();
            if (layout == null) return;

            RunConvert(new List<GameObject> { layout });
        }

        [MenuItem(Root + "Convert tất cả layout trong LevelSO", false, 12)]
        private static void ConvertAll()
        {
            List<GameObject> layouts = LevelAnchorConverter.FindLayoutPrefabsFromLevels();
            if (layouts.Count == 0)
            {
                Debug.LogWarning($"{Root}Convert: không tìm thấy layout prefab nào qua LevelSO.");
                return;
            }

            RunConvert(layouts);
        }

        [MenuItem(Root + "Kiểm tra layout đang chọn", false, 20)]
        private static void ValidateSelected()
        {
            GameObject layout = ResolveSelectedPrefab();
            if (layout == null) return;

            LevelLayoutValidator.Report report = LevelLayoutValidator.Validate(layout);
            Log(report);
        }

        [MenuItem(Root + "Kiểm tra tất cả layout (theo LevelSO)", false, 21)]
        private static void ValidateAll()
        {
            Log(LevelLayoutValidator.ValidateAll());
        }

        private static void RunConvert(List<GameObject> layouts)
        {
            LevelAnchorConverter.Options options = new LevelAnchorConverter.Options
            {
                DryRun = false,
                CreateVariants = true,
                RegisterPrefabs = true,
            };

            bool anyError = false;
            foreach (GameObject layout in layouts)
            {
                LevelAnchorConverter.Report report = LevelAnchorConverter.Convert(layout, options);
                Debug.Log(report.ToText(), layout);
                anyError |= report.HasErrors;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"{Root}Convert xong. Asset đã đổi — xem git diff để hoàn tác nếu cần.");
            if (anyError) Debug.LogError($"{Root}Convert có lỗi — đọc report ở trên trước khi chạy game.");
        }

        private static void Log(LevelLayoutValidator.Report report)
        {
            if (report.HasErrors) Debug.LogError(report.ToText());
            else Debug.Log(report.ToText());
        }

        private static GameObject ResolveSelectedPrefab()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null)
            {
                Debug.LogError($"{Root}chưa chọn GameObject/prefab nào (chọn layout prefab trong Project window).");
                return null;
            }

            GameObject prefab = PrefabUtility.IsPartOfPrefabAsset(selected)
                ? selected
                : PrefabUtility.GetCorrespondingObjectFromSource(selected);

            if (prefab == null)
            {
                Debug.LogError($"{Root}'{selected.name}' không thuộc prefab nào — chọn root của layout prefab.");
                return null;
            }

            return prefab;
        }
    }
}
