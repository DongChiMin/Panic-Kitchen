// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.IO;
using PanicKitchen.Holdable;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Thay visual station/vật cầm sang KayKit Restaurant Bits (idempotent, không đụng code runtime).
    /// Child visual cũ (__AssetPackVisual) chỉ bị tắt, không xoá → rollback được. Visual mới là child __KayKitVisual,
    /// tự co giãn + căn đáy/tâm theo footprint của visual cũ nên anchor/collider giữ nguyên.
    /// Menu: PanicKitchen/KayKit/Swap Station + Holdable Visuals
    /// </summary>
    public static class KayKitVisualSwapper
    {
        public const string KayKitDir = "Assets/Asset/KayKit_Restaurant_Bits_1.0_FREE/";
        public const string FbxDir = KayKitDir + "Assets/fbx (unity)/";
        public const string MaterialDir = KayKitDir + "Materials/";
        public const string CleanMatPath = MaterialDir + "M_KayKit.mat";

        const string Stations = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/";
        const string Holdables = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables/";
        const string OldVisual = "__AssetPackVisual";
        public const string NewVisual = "__KayKitVisual";

        /// <summary>Một phần mesh của visual: fbx + vị trí local (đơn vị KayKit, trước khi co giãn) + yaw.</summary>
        public struct Part
        {
            public string fbx; public Vector3 pos; public float yaw;
            public Part(string fbx, float x = 0, float y = 0, float z = 0, float yaw = 0) { this.fbx = fbx; pos = new Vector3(x, y, z); this.yaw = yaw; }
        }

        public class Spec { public string prefab; public Part[] parts; public float scale; public float footprint; public float footprintX; }

        /// <summary>Cạnh ô lưới của quầy (Cell 1.55 trừ khe hở). Quầy/crate được kéo XZ cho vừa ô, giữ chiều cao = ItemScale để khớp HoldPoint.</summary>
        public const float StationFootprint = 1.5f;

        /// <summary>Scale chuẩn của KayKit trong game (counter 2 đơn vị → ~1.2 m). Vật cầm dùng scale này thay vì co theo visual cũ.</summary>
        public const float ItemScale = 0.6f;

        /// <summary>Đĩa (và đồ ăn bày trên đĩa) to hơn đồ cầm thường cho dễ nhìn.</summary>
        public const float PlateScale = 0.85f;

        static Spec P(string prefab, params Part[] parts) => new Spec { prefab = prefab, parts = parts, footprint = StationFootprint };
        static Spec P(string prefab, float scale, params Part[] parts) => new Spec { prefab = prefab, parts = parts, scale = scale };

        /// <summary>Swap một prefab bất kỳ (dùng cho crate mới). scale=0 → co theo footprint visual cũ.</summary>
        public static bool SwapOne(string prefab, float scale, params Part[] parts) => Swap(new Spec { prefab = prefab, parts = parts, scale = scale, footprint = scale > 0 ? 0 : 1.4f });

        static readonly Spec[] Specs =
        {
            P(Stations + "CounterTop/Prefab/CounterTop.prefab", new Part("kitchencounter_straight_A")),
            P(Stations + "CounterTop/Prefab/CounterTop_isSpawn_HoldPoint.prefab", new Part("kitchencounter_straight_A")),
            P(Stations + "ChoppingBoard/Prefab/ChoppingBoard.prefab", new Part("kitchencounter_straight_A"), new Part("cuttingboard", 0, 1.0f, 0)),
            P(Stations + "StoveStation/Prefab/StoveStation.prefab", new Part("kitchencounter_straight_A"), new Part("stove_single_countertop")),
            new Spec { prefab = Stations + "SinkStation/Prefab/SinkStation.prefab", footprint = StationFootprint, footprintX = 2.6f, parts = new[] { new Part("kitchentable_sink", 1f, 0, 0, 180f), new Part("kitchentable_A", -1f, 0, 0) } },
            // Bàn xám (kitchentable) làm nền cho station đặc biệt để dễ phân biệt với CounterTop thường.
            P(Stations + "PlateStation/Prefab/PlateStation.prefab", new Part("kitchentable_A"), new Part("dishrack", 0, 1f, 0)),
            // Thùng = crate + nắp đậy, icon nguyên liệu nằm trên nắp; variant kế thừa visual này (xem KayKitStationRework). DeliveryCounter cũng do KayKitStationRework dựng.
            P(Stations + "IngredientCrate/Prefab/IngredientCrate.prefab", new Part("crate"), new Part("crate_lid", 0, 0.8f, 0)),
            P(Holdables + "Plate/Prefab/Plate.prefab", PlateScale, new Part("plate"), new Part("plate_dirty")),
            P(Holdables + "Pot/Prefab/Pot.prefab", ItemScale, new Part("pot_A")),
        };

        [MenuItem("PanicKitchen/KayKit/Swap Station + Holdable Visuals")]
        public static void SwapAll()
        {
            EnsureMaterials();
            int ok = 0;
            foreach (Spec s in Specs) if (Swap(s)) ok++;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[KayKitVisualSwapper] Đã swap {ok}/{Specs.Length} prefab.");
        }

        /// <summary>Swap lại đúng vài prefab trong bảng Specs (khớp đuôi đường dẫn), không đụng phần còn lại để giữ chỉnh tay.</summary>
        public static int SwapOnly(params string[] prefabSuffixes)
        {
            EnsureMaterials();
            int ok = 0;
            foreach (Spec s in Specs)
            {
                foreach (string suffix in prefabSuffixes)
                {
                    if (!s.prefab.EndsWith(suffix)) continue;
                    if (Swap(s)) ok++;
                    break;
                }
            }
            return ok;
        }

        // ---------- Material ----------
        // Dùng material nhúng sẵn của FBX KayKit (atlas). Nhúng thì read-only → copy một lần thành .mat để bật Emission (highlight).
        public static Material CleanMaterial => AssetDatabase.LoadAssetAtPath<Material>(CleanMatPath);

        public static void EnsureMaterials()
        {
            if (CleanMaterial != null)
            {
                var existing = CleanMaterial;
                existing.EnableKeyword("_EMISSION");
                existing.SetColor("_EmissionColor", new Color(0.03f, 0.03f, 0.03f));
                existing.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // None → URP coi emission = đen và tắt keyword _EMISSION khi reimport
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(CleanMatPath, ImportAssetOptions.ForceUpdate);
                return;
            }
            Directory.CreateDirectory(MaterialDir);
            AssetDatabase.Refresh();

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxDir + "plate.fbx");
            Material embedded = fbx != null ? fbx.GetComponentInChildren<Renderer>(true).sharedMaterial : null;
            if (embedded == null) { Debug.LogError("[KayKitVisualSwapper] Không thấy material nhúng trong plate.fbx"); return; }

            var clean = new Material(embedded);
            // Highlight (HighlightEmission) cần keyword Emission; _EmissionColor đen = không ảnh hưởng khi không highlight.
            clean.EnableKeyword("_EMISSION");
            clean.SetColor("_EmissionColor", new Color(0.03f, 0.03f, 0.03f)); // gần đen (≥0.03): URP tự tắt keyword Emission nếu màu quá tối → mất highlight
            clean.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // None → URP coi emission = đen và tắt keyword _EMISSION khi reimport
            AssetDatabase.CreateAsset(clean, CleanMatPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[KayKitVisualSwapper] Material từ FBX: shader={embedded.shader.name}, baseMap={(embedded.HasProperty("_BaseMap") ? embedded.GetTexture("_BaseMap") : null)}");
        }

        // ---------- Swap ----------
        public static bool Swap(Spec s)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(s.prefab) == null)
            {
                Debug.LogWarning("[KayKitVisualSwapper] Không thấy prefab: " + s.prefab);
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(s.prefab);
            try
            {
                Transform old = root.transform.Find(OldVisual);
                Bounds? target = old != null && old.gameObject.activeSelf ? RendererBounds(old) : (Bounds?)null;
                if (target == null) target = ExistingKayKitBounds(root);

                // Variant crate: tắt visual của base (nếu có) thay vì xoá — không xoá được con của prefab gốc.
                Transform inherited = root.transform.Find(NewVisual);
                string childName = NewVisual;
                if (inherited != null && PrefabUtility.IsPartOfPrefabInstance(inherited))
                {
                    inherited.gameObject.SetActive(false);
                    childName = NewVisual + "_Variant";
                }
                Transform prev = root.transform.Find(childName);
                if (prev != null && !PrefabUtility.IsPartOfPrefabInstance(prev)) Object.DestroyImmediate(prev.gameObject);

                if (old != null) old.gameObject.SetActive(false);

                // Visual gốc không đặt tên __AssetPackVisual: Plate có child "Visual", Pot có "PotLiquid" + "pot_A" (tắt) — xoá để không bị 2 mesh.
                foreach (string legacy in s.prefab.EndsWith("Plate.prefab") ? new[] { "Visual" } : s.prefab.EndsWith("Pot.prefab") ? new[] { "PotLiquid", "pot_A" } : new string[0])
                {
                    Transform lt = root.transform.Find(legacy);
                    if (lt != null) Object.DestroyImmediate(lt.gameObject);
                }

                var holder = new GameObject(childName).transform;
                holder.SetParent(root.transform, false);
                foreach (Part part in s.parts)
                {
                    var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxDir + part.fbx + ".fbx");
                    if (fbx == null) { Debug.LogError("Thiếu fbx KayKit: " + part.fbx); return false; }
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder);
                    inst.transform.localPosition = part.pos;
                    inst.transform.localRotation = Quaternion.Euler(0, part.yaw, 0);
                    foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    ApplyMaterial(inst);
                }

                if (s.footprint > 0) FitFootprint(holder, root.transform, s.footprintX > 0 ? s.footprintX : s.footprint, s.footprint, target);
                else if (target.HasValue) Fit(holder, root.transform, target.Value, s.scale);
                else Debug.LogWarning("[KayKitVisualSwapper] Không có footprint cũ cho " + s.prefab + " — giữ scale 1.");

                if (s.prefab.EndsWith("Plate.prefab")) WirePlate(root, holder);
                else if (s.prefab.EndsWith("Pot.prefab")) WirePot(root, holder);
                ClearHighlightTargets(root);

                PrefabUtility.SaveAsPrefabAsset(root, s.prefab);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void ApplyMaterial(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = CleanMaterial;
                r.sharedMaterials = mats;
            }
        }

        // Renderer.bounds trong prefab-contents có thể trễ so với transform vừa đổi → tính từ mesh bounds + localToWorldMatrix (luôn mới).
        static Bounds WorldBounds(Renderer r)
        {
            Mesh mesh = null;
            if (r is SkinnedMeshRenderer smr) mesh = smr.sharedMesh;
            else if (r is MeshRenderer) { var mf = r.GetComponent<MeshFilter>(); if (mf != null) mesh = mf.sharedMesh; }
            if (mesh == null) return r.bounds;

            Matrix4x4 m = r.transform.localToWorldMatrix;
            Bounds lb = mesh.bounds;
            Vector3 c = lb.center, e = lb.extents;
            Bounds wb = new Bounds(m.MultiplyPoint3x4(c + new Vector3(e.x, e.y, e.z)), Vector3.zero);
            for (int i = 0; i < 8; i++)
                wb.Encapsulate(m.MultiplyPoint3x4(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
            return wb;
        }

        public static Bounds? RendererBounds(Transform t)
        {
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(false))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                Bounds rb = WorldBounds(r);
                if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
            }
            return any ? b : (Bounds?)null;
        }

        static Bounds? ExistingKayKitBounds(GameObject root)
        {
            Transform t = root.transform.Find(NewVisual);
            return t != null ? RendererBounds(t) : null;
        }

        // Kéo XZ cho vừa ô lưới (footprint × footprint), y = ItemScale; căn đáy theo y cũ (nếu có), tâm XZ về gốc station.
        static void FitFootprint(Transform holder, Transform root, float footprintX, float footprintZ, Bounds? old)
        {
            Bounds? nb = RendererBounds(holder);
            if (!nb.HasValue) return;
            Bounds n = nb.Value;
            Vector3 ls = root.lossyScale;
            holder.localScale = new Vector3(footprintX / n.size.x / ls.x, ItemScale / ls.y, footprintZ / n.size.z / ls.z);
            n = RendererBounds(holder).Value;
            float bottom = old.HasValue ? old.Value.min.y : root.position.y;
            holder.position += new Vector3(root.position.x - n.center.x, bottom - n.min.y, root.position.z - n.center.z);
        }

        // Co đều theo XZ (min tỉ lệ), căn đáy + tâm XZ trùng bounds cũ. Làm trong world space (root ở gốc tọa độ).
        static void Fit(Transform holder, Transform root, Bounds target, float fixedScale)
        {
            Bounds? nb = RendererBounds(holder);
            if (!nb.HasValue) return;
            Bounds n = nb.Value;
            float s = fixedScale > 0 ? fixedScale : Mathf.Min(target.size.x / Mathf.Max(n.size.x, 1e-4f), target.size.z / Mathf.Max(n.size.z, 1e-4f));
            Vector3 ls = root.lossyScale;
            holder.localScale = new Vector3(s / ls.x, s / ls.y, s / ls.z);

            n = RendererBounds(holder).Value;
            Vector3 delta = new Vector3(target.center.x - n.center.x, target.min.y - n.min.y, target.center.z - n.center.z);
            holder.position += delta;
        }

        // ---------- Wiring ----------
        static void WirePlate(GameObject root, Transform holder)
        {
            var plate = root.GetComponentInChildren<Plate>(true);
            if (plate == null || holder.childCount < 2) return;
            GameObject clean = holder.GetChild(0).gameObject, dirty = holder.GetChild(1).gameObject;
            clean.SetActive(true);
            dirty.SetActive(false);
            var so = new SerializedObject(plate);
            so.FindProperty("_renderer").objectReferenceValue = clean.GetComponentInChildren<Renderer>(true);
            so.FindProperty("_cleanVisual").objectReferenceValue = clean;
            so.FindProperty("_dirtyVisual").objectReferenceValue = dirty;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Pot: súp = đĩa cylinder dẹt trong nồi, nhuộm màu bằng _BaseColor như PotVisual đang làm.
        public static void WirePot(GameObject root, Transform holder, float liquidY = 0.36f, float liquidScale = 0.86f)
        {
            var pv = root.GetComponentInChildren<PotVisual>(true);
            if (pv == null) return;
            var liquid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            liquid.name = "Liquid";
            Object.DestroyImmediate(liquid.GetComponent<Collider>());
            liquid.transform.SetParent(holder, false);
            liquid.transform.localPosition = new Vector3(0, liquidY, 0);     // đơn vị KayKit (nồi cao 0.5, rộng 1.0)
            liquid.transform.localScale = new Vector3(liquidScale, 0.01f, liquidScale);
            var liquidMat = AssetDatabase.LoadAssetAtPath<Material>(Holdables + "Pot/Material/PotLiquid.mat");
            if (liquidMat != null) liquid.GetComponent<Renderer>().sharedMaterial = liquidMat;

            var so = new SerializedObject(pv);
            so.FindProperty("_liquidRoot").objectReferenceValue = liquid;
            var arr = so.FindProperty("_liquidRenderers");
            arr.arraySize = 1;
            arr.GetArrayElementAtIndex(0).objectReferenceValue = liquid.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Để HighlightEmission tự gom renderer (gồm visual mới) thay vì danh sách trỏ vào visual cũ đã tắt.
        public static void ClearHighlightTargets(GameObject root)
        {
            foreach (var h in root.GetComponentsInChildren<PanicKitchen.Core.HighlightEmission>(true))
            {
                var so = new SerializedObject(h);
                var t = so.FindProperty("_targets");
                if (t != null) t.arraySize = 0;
                var o = so.FindProperty("_overlays");
                if (o != null) o.arraySize = 0;
                var hc = so.FindProperty("_highlightColor");
                if (hc != null) hc.colorValue = new Color(0.8f, 0.65f, 0.1f);   // KayKit dùng URP Lit: emission cộng thẳng, cần sáng hơn shader highlight của Overcooked
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
