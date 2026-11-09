// Thuộc Assembly: PanicKitchen.LevelEditor
using System.Collections.Generic;
using PanicKitchen.Item;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Nâng cấp level prefab kiểu cũ (anchor nằm trực tiếp dưới root, env ở WorldSO) sang cấu trúc
    /// LevelRoot { Environment, Layout }: anchor vào Layout, env của world được copy (unpack hẳn) vào Environment.
    /// Idempotent: prefab đã có LevelRoot thì bỏ qua. Thay đổi nằm trong asset → dùng git để hoàn tác.
    /// </summary>
    internal static class LevelUpgradeMenu
    {
        [MenuItem("PanicKitchen/Level Editor/Nâng cấp mọi level lên LevelRoot", false, 20)]
        private static void UpgradeAllMenu() => UpgradeAll(true);

        internal static void UpgradeAll(bool confirm)
        {
            // Một prefab có thể được nhiều LevelSO dùng chung → gom theo đường dẫn, lấy world của level đầu tiên.
            var todo = new Dictionary<string, LevelSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:LevelSO"))
            {
                LevelSO level = AssetDatabase.LoadAssetAtPath<LevelSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (level == null || level.levelPrefab == null || level.levelPrefab.GetComponent<LevelRoot>() != null) continue;
                string path = AssetDatabase.GetAssetPath(level.levelPrefab);
                if (!todo.ContainsKey(path)) todo.Add(path, level);
            }

            if (todo.Count == 0) { Debug.Log("[LevelUpgrade] Mọi level prefab đã có LevelRoot."); return; }
            if (confirm && !EditorUtility.DisplayDialog("Nâng cấp level prefab",
                    $"{todo.Count} level prefab sẽ được ghi lại (anchor → Layout, env của world → Environment). Dùng git để hoàn tác. Tiếp tục?", "Nâng cấp", "Huỷ")) return;

            foreach (KeyValuePair<string, LevelSO> kv in todo) Upgrade(kv.Key, kv.Value);

            AssetDatabase.SaveAssets();
            Debug.Log($"[LevelUpgrade] Xong {todo.Count} prefab. Chạy 'PanicKitchen/Level Layout/Kiểm tra tất cả layout' để validate.");
        }

        private static void Upgrade(string path, LevelSO level)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var env = new GameObject(LevelRoot.EnvironmentName).transform;
                var layout = new GameObject(LevelRoot.LayoutName).transform;

                // Gom con cũ vào Layout trước khi thêm 2 nhánh mới.
                var oldChildren = new List<Transform>();
                foreach (Transform c in root.transform) oldChildren.Add(c);
                env.SetParent(root.transform, false);
                layout.SetParent(root.transform, false);
                foreach (Transform c in oldChildren) c.SetParent(layout, true);

                GameObject worldEnv = level.world != null ? level.world.environmentPrefab : null;
                if (worldEnv != null)
                {
                    GameObject e = (GameObject)PrefabUtility.InstantiatePrefab(worldEnv, root.transform);
                    PrefabUtility.UnpackPrefabInstance(e, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    var kids = new List<Transform>();
                    foreach (Transform c in e.transform) kids.Add(c);
                    foreach (Transform c in kids) c.SetParent(env, true);
                    Object.DestroyImmediate(e);
                }
                else Debug.LogWarning($"[LevelUpgrade] '{level.name}' không có world/environmentPrefab — Environment để trống.");

                root.AddComponent<LevelRoot>().Configure(env, layout);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[LevelUpgrade] {path}: {oldChildren.Count} anchor → Layout, env '{(worldEnv != null ? worldEnv.name : "-")}' → Environment.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
