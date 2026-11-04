// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.Linq;
using PanicKitchen.Item;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// - Chuẩn hoá material nguyên liệu Overcooked cho highlight (bật Emission đồng nhất, bỏ emission nền) + màu highlight như KayKit.
    /// - Đặt CookTime cho burger (thịt phải nấu), đánh dấu thịt chỉ nấu được trên chảo (IngredientSO.cookware = Pan).
    /// - Dựng prefab Pan (chảo KayKit) từ Pot: cùng component/cấu trúc, chỉ khác visual + loại dụng cụ; đăng ký NetworkPrefabsList.
    /// - Level đã dựng: đổi Pot ở các bếp thành Pan cho level có thịt (không sinh lại layout, giữ chỉnh tay).
    /// Chạy lại bao nhiêu lần cũng được. Menu: PanicKitchen/KayKit/Setup Cookware (Pan, highlight, cook time)
    /// </summary>
    public static class KayKitCookwareSetup
    {
        const string Holdables = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/";
        const string PotPath = Holdables + "Pot/Prefab/Pot.prefab";
        const string PanDir = Holdables + "Pan/Prefab/";
        const string PanPath = PanDir + "Pan.prefab";
        const string DataDir = "Assets/_Project/Modules/F3_ItemData/Data/";
        const string LayoutDir = DataDir + "Level/Prefab/";

        // Level có thịt cần chảo. Layout khác (Level 1 chỉ salad, MechanicTest) giữ nguyên.
        static readonly string[] PanLayouts = { "Layout_Tutorial", "Layout_W1_2", "Layout_W1_3", "Layout_W1_4", "Layout_W1_5" };

        [MenuItem("PanicKitchen/KayKit/Setup Cookware (Pan, highlight, cook time)")]
        public static void Run()
        {
            int mats = NormalizeIngredientMaterials();
            int prefabs = FixIngredientHighlight();
            int dishes = SetCookTimes();
            bool meat = SetMeatCookware();
            bool pan = BuildPan();
            int layouts = pan ? SwapStovePots() : 0;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[KayKitCookwareSetup] material {mats}, prefab nguyên liệu {prefabs}, cooktime {dishes}, thịt=Pan {meat}, Pan {(pan ? "ok" : "LỖI")}, layout đổi chảo {layouts}.");
        }

        // Material OC không đồng nhất: có cái tắt keyword _EMISSION (không sáng), có cái emission nền sáng sẵn (nhìn như luôn highlight).
        static int NormalizeIngredientMaterials()
        {
            var seen = new HashSet<Material>();
            foreach (string path in IngredientPrefabPaths())
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null || !m.HasProperty("_EmissionColor")) continue;
                        if (!seen.Add(m)) continue;
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", new Color(0.03f, 0.03f, 0.03f));   // ≥0.03: URP tự tắt keyword nếu emission quá tối
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                        EditorUtility.SetDirty(m);
                    }
                }
            }
            AssetDatabase.SaveAssets();
            foreach (Material m in seen) AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(m), ImportAssetOptions.ForceUpdate);
            return seen.Count;
        }

        static IEnumerable<string> IngredientPrefabPaths()
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { Holdables + "Ingredient/Prefab" }).Select(AssetDatabase.GUIDToAssetPath);
        }

        static int FixIngredientHighlight()
        {
            int n = 0;
            foreach (string path in IngredientPrefabPaths())
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    KayKitVisualSwapper.ClearHighlightTargets(root);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    n++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            return n;
        }

        // CookTime của dish quyết định tổng thời gian thanh progress của nồi/chảo; =0 thì thanh đứng yên.
        static int SetCookTimes()
        {
            int n = 0;
            foreach (string id in new[] { "burger_plain", "burger_cheese", "burger_cheese_lettuce" })
            {
                var dish = AssetDatabase.LoadAssetAtPath<DishSO>(DataDir + "Dish/Dish_" + id + ".asset");
                if (dish == null || dish.CookTime > 0f) continue;
                dish.CookTime = 8f;
                EditorUtility.SetDirty(dish);
                n++;
            }
            return n;
        }

        static bool SetMeatCookware()
        {
            var meat = AssetDatabase.LoadAssetAtPath<IngredientSO>(DataDir + "Ingredient/Meat.asset");
            if (meat == null) return false;
            meat.cookware = CookwareType.Pan;
            EditorUtility.SetDirty(meat);
            return true;
        }

        static bool BuildPan()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PanPath) == null)
            {
                System.IO.Directory.CreateDirectory(PanDir);
                AssetDatabase.Refresh();
                if (!AssetDatabase.CopyAsset(PotPath, PanPath)) { Debug.LogError("[KayKitCookwareSetup] Không copy được Pot.prefab"); return false; }
            }

            // Dựng lại visual (pan_A, scale như Pot) rồi gắn "súp" dẹt hơn cho vừa lòng chảo.
            var spec = new KayKitVisualSwapper.Spec { prefab = PanPath, scale = KayKitVisualSwapper.ItemScale, parts = new[] { new KayKitVisualSwapper.Part("pan_A") } };
            KayKitVisualSwapper.EnsureMaterials();
            if (!KayKitVisualSwapper.Swap(spec)) return false;

            GameObject root = PrefabUtility.LoadPrefabContents(PanPath);
            try
            {
                root.name = "Pan";
                Transform holder = root.transform.Find(KayKitVisualSwapper.NewVisual);
                holder.localRotation = Quaternion.Euler(0f, -180f, 0f);   // tay cầm chảo quay về phía sau
                Transform oldLiquid = holder.Find("Liquid");
                if (oldLiquid != null) Object.DestroyImmediate(oldLiquid.gameObject);
                KayKitVisualSwapper.WirePot(root, holder, 0.14f, 0.86f);

                var adapter = root.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Name == "PotNetworkAdapter");
                if (adapter == null) { Debug.LogError("[KayKitCookwareSetup] Pan thiếu PotNetworkAdapter"); return false; }
                var so = new SerializedObject(adapter);
                so.FindProperty("_cookwareType").enumValueIndex = (int)CookwareType.Pan;
                so.ApplyModifiedPropertiesWithoutUndo();

                // Capsule của Pot (r 0.5, cao 1) quá cao cho chảo.
                var capsule = root.GetComponent<CapsuleCollider>();
                if (capsule != null) { capsule.height = 0.6f; capsule.radius = 0.45f; }

                PrefabUtility.SaveAsPrefabAsset(root, PanPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            var panAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PanPath);
            NetworkPrefabRegistration.EnsureRegistered(panAsset, out string message);
            Debug.Log("[KayKitCookwareSetup] Pan: " + message);
            return true;
        }

        static int SwapStovePots()
        {
            var pan = AssetDatabase.LoadAssetAtPath<GameObject>(PanPath);
            var pot = AssetDatabase.LoadAssetAtPath<GameObject>(PotPath);
            int n = 0;
            foreach (string layout in PanLayouts)
            {
                string path = LayoutDir + layout + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool changed = false;
                    foreach (var anchor in root.GetComponentsInChildren<PanicKitchen.Network.Gameplay.LevelAnchor>(true))
                    {
                        var so = new SerializedObject(anchor);
                        var prop = so.FindProperty("_initialItemPrefab");
                        if (prop.objectReferenceValue == null || prop.objectReferenceValue != pot) continue;
                        prop.objectReferenceValue = pan;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                        n++;
                    }
                    if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            return n;
        }
    }
}
