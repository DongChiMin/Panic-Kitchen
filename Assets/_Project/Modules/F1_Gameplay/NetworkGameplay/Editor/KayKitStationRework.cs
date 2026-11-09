// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng lại các station đặc biệt theo thiết kế "đồ ăn Overcooked + nội thất KayKit":
    /// thùng nguyên liệu = crate + nắp (icon nằm trên nắp), PlateStation/Sink dùng bàn xám (kitchentable) khác CounterTop,
    /// ChoppingBoard có dao nằm trên thớt (ẩn khi đang chặt, đã có logic sẵn ở ChoppingBoardNetworkAdapter),
    /// DeliveryCounter = quầy + cửa sổ wall_orderwindow_decorated nằm trong dãy tường. Chạy lại bao nhiêu lần cũng được.
    /// Menu: PanicKitchen/KayKit/Rework Stations
    /// </summary>
    public static class KayKitStationRework
    {
        const string Stations = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/";
        const string VariantDir = Stations + "IngredientCrate/Prefab/Variants";
        const float K = KayKitVisualSwapper.ItemScale;

        /// <summary>Mặt trên nắp thùng (local của station) — icon nằm ngay trên.</summary>
        const float CrateTopY = K + 0.005f;
        const float IconSize = 1.1f;

        /// <summary>Độ lùi của cửa sổ so với tâm DeliveryCounter: mặt trước của tường trùng mép sau ô lưới (nửa ô 0.75 + nửa dày tường).</summary>
        public const float WindowBackZ = 0.75f + 0.9f * K * 0.5f;

        [MenuItem("PanicKitchen/KayKit/Rework Stations")]
        public static void Run()
        {
            int swapped = KayKitVisualSwapper.SwapOnly("IngredientCrate/Prefab/IngredientCrate.prefab", "PlateStation.prefab", "SinkStation.prefab");
            int variants = FixCrateVariants();
            bool knife = AddKnife();
            int delivery = BuildDelivery();
            KayKitHoldPointAligner.AlignAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[KayKitStationRework] swap {swapped}/3, crate variant {variants}, dao {(knife ? "ok" : "LỖI")}, delivery {delivery}.");
        }

        // Variant bỏ visual riêng (crate_xxx có sẵn nguyên liệu bên trong), dùng lại visual của base (crate + nắp) và bật icon trên nắp.
        static int FixCrateVariants()
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { VariantDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform own = root.transform.Find(KayKitVisualSwapper.NewVisual + "_Variant");
                    if (own != null) Object.DestroyImmediate(own.gameObject);

                    Transform inherited = root.transform.Find(KayKitVisualSwapper.NewVisual);
                    if (inherited != null) inherited.gameObject.SetActive(true);

                    Transform icon = root.transform.Find("__IngredientIcon");
                    if (icon != null)
                    {
                        icon.gameObject.SetActive(true);
                        var iconComp = root.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Name == "IngredientCrateIcon");
                        if (iconComp != null)
                        {
                            var so = new SerializedObject(iconComp);
                            so.FindProperty("_localPosition").vector3Value = new Vector3(0f, CrateTopY, 0f);
                            so.FindProperty("_worldSize").floatValue = IconSize;
                            so.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    count++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return count;
        }

        // Dao KayKit nằm ngang trên thớt. Ref _knife có sẵn trong ChoppingBoard; ChoppingBoardNetworkAdapter tự ẩn/hiện.
        static bool AddKnife()
        {
            string path = Stations + "ChoppingBoard/Prefab/ChoppingBoard.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform holder = root.transform.Find(KayKitVisualSwapper.NewVisual);
                var board = root.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Name == "ChoppingBoard");
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitVisualSwapper.FbxDir + "knife.fbx");
                if (holder == null || board == null || fbx == null) return false;

                Transform old = holder.Find("Knife");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var knife = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder);
                knife.name = "Knife";
                foreach (var c in knife.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                KayKitVisualSwapper.ApplyMaterial(knife);
                // Thớt đặt ở y=1.0 (đơn vị KayKit), dày 0.15; dao nằm ngang (xoay X 90°) tâm lệch về một bên.
                knife.transform.localPosition = new Vector3(0.3f, 1.21f, -0.36f);
                knife.transform.localRotation = Quaternion.Euler(90f, 20f, 0f);

                var so = new SerializedObject(board);
                so.FindProperty("_knife").objectReferenceValue = knife;
                so.ApplyModifiedPropertiesWithoutUndo();
                KayKitVisualSwapper.ClearHighlightTargets(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("PanicKitchen/KayKit/Rebuild DeliveryCounter")]
        static void RebuildDeliveryMenu()
        {
            Debug.Log($"[KayKitStationRework] delivery {BuildDelivery()}.");
        }

        // DeliveryCounter chiếm 2 ô: chỉ còn cửa sổ order trong dãy tường (không quầy) + tấm đệm vàng có mũi tên trên sàn
        // (đúng vùng collider 3.0 x 1.5) để người chơi nhận ra đây là chỗ nộp món.
        public static int BuildDelivery()
        {
            int count = 0;
            foreach (string name in new[] { "DeliveryCounter", "DeliveryCounter_scale" })
            {
                string path = Stations + "DeliveryCounter/Prefab/" + name + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    // Variant không xoá được visual kế thừa từ base → base đã dựng lại thì variant không cần làm gì.
                    if (PrefabUtility.GetCorrespondingObjectFromSource(root) != null) { count++; continue; }

                    Transform prev = root.transform.Find(KayKitVisualSwapper.NewVisual);
                    if (prev != null) Object.DestroyImmediate(prev.gameObject);

                    KayKitVisualSwapper.EnsureMaterials();
                    var holder = new GameObject(KayKitVisualSwapper.NewVisual).transform;
                    holder.SetParent(root.transform, false);

                    AddPart(holder, "wall_orderwindow_decorated", new Vector3(0, 0, WindowBackZ), Vector3.one * K);
                    AddDeliveryMarker(holder);

                    var box = root.GetComponent<BoxCollider>();
                    if (box != null) { box.center = new Vector3(0, K * 0.5f, 0); box.size = new Vector3(3.0f, K, 1.5f); }

                    KayKitVisualSwapper.ClearHighlightTargets(root);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    count++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return count;
        }

        // Tấm đệm vàng (viền cam + lõi sáng) phủ vùng nhận đĩa, 3 mũi tên cam chỉ về phía cửa sổ (+z).
        static void AddDeliveryMarker(Transform holder)
        {
            var marker = new GameObject("DeliveryMarker").transform;
            marker.SetParent(holder, false);

            // Thảm trải sàn: viền đỏ cam dày + lòng vàng ấm + một mũi tên lớn — nổi trên sàn caro nhưng ít chi tiết, không chói.
            Material border = MarkerMaterial("Mat_DeliveryBorder", new Color(0.82f, 0.36f, 0.22f));
            Material inner = MarkerMaterial("Mat_DeliveryInner", new Color(0.98f, 0.80f, 0.45f));
            Material arrow = MarkerMaterial("Mat_DeliveryArrow", new Color(0.82f, 0.36f, 0.22f));

            AddSlab(marker, "RugBorder", new Vector3(0f, 0.025f, 0f), 0f, new Vector3(2.7f, 0.012f, 1.35f), border);
            AddSlab(marker, "RugInner", new Vector3(0f, 0.032f, 0f), 0f, new Vector3(2.3f, 0.012f, 0.95f), inner);
            // 2 mũi tên trượt liên tục về phía cửa sổ (ScrollingChevrons) để người chơi dễ chú ý.
            var arrows = new GameObject("Arrows").transform;
            arrows.SetParent(marker, false);
            arrows.localPosition = new Vector3(0f, 0.04f, 0f);
            arrows.gameObject.AddComponent<PanicKitchen.Stations.ScrollingChevrons>();
            for (int i = 0; i < 2; i++)
            {
                var chevron = new GameObject("Chevron").transform;
                chevron.SetParent(arrows, false);
                // Hai thanh 0.45 x 0.13 xoay ±45°: tâm lệch x = ±(0.225 - 0.065)·cos45 ≈ ±0.113 để góc ngoài ở đỉnh chạm đúng x = 0 → mũi nhọn kín, không hở.
                AddSlab(chevron, "ArrowL", new Vector3(-0.113f, 0f, 0f), 45f, new Vector3(0.13f, 0.012f, 0.45f), arrow);
                AddSlab(chevron, "ArrowR", new Vector3(0.113f, 0f, 0f), -45f, new Vector3(0.13f, 0.012f, 0.45f), arrow);
            }
        }

        static void AddSlab(Transform parent, string name, Vector3 localPos, float yaw, Vector3 size, Material mat)
        {
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = name;
            Object.DestroyImmediate(slab.GetComponent<Collider>());
            slab.transform.SetParent(parent, false);
            slab.transform.localPosition = localPos;
            slab.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            slab.transform.localScale = size;
            var r = slab.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal static Material MarkerMaterial(string name, Color color)
        {
            string path = KayKitVisualSwapper.MaterialDir + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void AddPart(Transform holder, string fbxName, Vector3 localPos, Vector3 scale)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitVisualSwapper.FbxDir + fbxName + ".fbx");
            if (fbx == null) { Debug.LogError("Thiếu fbx KayKit: " + fbxName); return; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            KayKitVisualSwapper.ApplyMaterial(inst);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = scale;
        }
    }
}
