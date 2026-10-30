// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Chuyển station prefab instance trong layout prefab thành <see cref="LevelAnchor"/>.
    ///
    /// VÌ SAO CẦN: NGO không cho network prefab chứa network prefab con, nên layout prefab không thể
    /// là network prefab nếu bên trong còn station prefab instance. Để nguyên instance thì mỗi station
    /// bị spawn như object động riêng lẻ và client phải tự resolve globalObjectIdHash của nó — nguồn
    /// gốc lỗi "NetworkPrefab could not be found. Is the prefab registered with Bootstrap?".
    ///
    /// CÁCH LÀM: mỗi instance được thay bằng một GameObject rỗng mang component LevelAnchor, giữ đúng
    /// vị trí/xoay/kích thước và trỏ tới PREFAB GỐC đã đăng ký. Instance có property override ngoài
    /// transform (ví dụ <c>PlateSpawnerNetworkAdapter._isSpawn</c>) được tách thành PREFAB VARIANT để
    /// không mất hành vi, và variant được đăng ký vào NetworkPrefabsList.
    ///
    /// Chạy: menu PanicKitchen/Level Layout, hoặc gọi <see cref="Convert"/> từ code editor.
    /// </summary>
    public static class LevelAnchorConverter
    {
        public sealed class Options
        {
            /// <summary>Chỉ phân tích, không sửa asset.</summary>
            public bool DryRun = true;

            /// <summary>Instance có override ngoài transform sẽ được tách thành prefab variant.</summary>
            public bool CreateVariants = true;

            /// <summary>Tự thêm prefab/variant vào NetworkPrefabsList.</summary>
            public bool RegisterPrefabs = true;
        }

        public sealed class Report
        {
            public string LayoutPath = string.Empty;
            public bool DryRun;
            public int CandidateCount;
            public int AnchorCount;
            public int VariantCount;
            public int VisualCount;

            public readonly List<string> Actions = new List<string>();
            public readonly List<string> Warnings = new List<string>();
            public readonly List<string> Errors = new List<string>();

            public bool HasErrors => Errors.Count > 0;

            public string ToText()
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"[LevelAnchorConverter] {LayoutPath} {(DryRun ? "(dry-run)" : "(đã ghi)")}");
                sb.AppendLine($"  instance station: {CandidateCount} · anchor: {AnchorCount} · variant: {VariantCount} · node visual giữ nguyên: {VisualCount}");

                Append(sb, "Actions", Actions);
                Append(sb, "Warnings", Warnings);
                Append(sb, "Errors", Errors);
                return sb.ToString();
            }

            private static void Append(StringBuilder sb, string title, List<string> lines)
            {
                if (lines.Count == 0) return;
                sb.AppendLine($"  {title}:");
                foreach (string line in lines) sb.AppendLine($"    - {line}");
            }
        }

        /// <summary>Một property override của instance, kèm node chứa nó (rỗng = chính instance root).</summary>
        private sealed class Override
        {
            public string NodePath;
            public PropertyModification Modification;
        }

        /// <summary>
        /// Gộp instance giống nhau vào chung một variant, và chặn hai override set khác giá trị
        /// vô tình ghi đè lên nhau (signature khác nhau ⇒ tên file khác nhau).
        /// </summary>
        private sealed class VariantCache
        {
            public readonly Dictionary<string, GameObject> BySignature = new Dictionary<string, GameObject>();
            public readonly Dictionary<string, string> SignatureByPath = new Dictionary<string, string>();
        }

        private sealed class Entry
        {
            public string Path;
            public string Name;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
            public bool ActiveSelf;
            public int Layer;
            public int SiblingIndex;

            public GameObject SourcePrefab;         // prefab asset mà instance trỏ tới
            public GameObject ResolvedPrefab;       // prefab sẽ được anchor spawn (variant nếu có override)
            public readonly List<Override> Overrides = new List<Override>();
            public bool HasScaleOverride;
            public bool NeedsVariant;

            public string SourcePath => AssetDatabase.GetAssetPath(SourcePrefab);
        }

        // ---------------------------------------------------------------- entry points

        /// <summary>Phân tích layout prefab, không sửa asset.</summary>
        public static Report Analyze(GameObject layoutPrefab)
        {
            return Convert(layoutPrefab, new Options { DryRun = true });
        }

        /// <summary>Convert layout prefab sang kiến trúc anchor.</summary>
        public static Report Convert(GameObject layoutPrefab, Options options)
        {
            Report report = new Report { DryRun = options.DryRun };
            if (layoutPrefab == null)
            {
                report.Errors.Add("Chưa chọn layout prefab.");
                return report;
            }

            report.LayoutPath = AssetDatabase.GetAssetPath(layoutPrefab);
            if (string.IsNullOrEmpty(report.LayoutPath) || !report.LayoutPath.EndsWith(".prefab"))
            {
                report.Errors.Add($"'{layoutPrefab.name}' không phải prefab asset trên disk.");
                return report;
            }

            List<Entry> entries = CollectEntries(layoutPrefab, report);
            report.CandidateCount = entries.Count;

            if (report.HasErrors || options.DryRun)
            {
                ReportVariantPlan(entries, report, options);
                return report;
            }

            // Pass 1: tạo variant (phải làm ngoài prefab contents mode).
            VariantCache cache = new VariantCache();
            foreach (Entry entry in entries)
            {
                if (entry.NeedsVariant && options.CreateVariants)
                {
                    entry.ResolvedPrefab = CreateVariant(entry, report, options, cache);
                }
            }

            foreach (Entry entry in entries)
            {
                if (entry.ResolvedPrefab == null)
                {
                    report.Errors.Add($"'{entry.Name}': không xác định được prefab để spawn.");
                }
            }

            if (report.HasErrors) return report;

            // Pass 2: ghi anchor vào layout prefab.
            ApplyEntries(report.LayoutPath, entries, report);
            return report;
        }

        /// <summary>Tất cả layout prefab đang được LevelSO tham chiếu.</summary>
        public static List<GameObject> FindLayoutPrefabsFromLevels()
        {
            List<GameObject> layouts = new List<GameObject>();
            foreach (string guid in AssetDatabase.FindAssets("t:LevelSO"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                LevelSO level = AssetDatabase.LoadAssetAtPath<LevelSO>(path);
                if (level == null || level.levelPrefab == null) continue;
                if (!layouts.Contains(level.levelPrefab)) layouts.Add(level.levelPrefab);
            }

            return layouts;
        }

        // ---------------------------------------------------------------- pass 1: thu thập

        private static List<Entry> CollectEntries(GameObject layoutPrefab, Report report)
        {
            List<Entry> entries = new List<Entry>();
            string layoutPath = AssetDatabase.GetAssetPath(layoutPrefab);
            GameObject root = PrefabUtility.LoadPrefabContents(layoutPath);

            try
            {
                if (root.GetComponent<NetworkObject>() != null)
                {
                    report.Errors.Add("Layout root đang có NetworkObject. Kiến trúc anchor yêu cầu layout KHÔNG phải " +
                                      "network prefab (nó chỉ là visual + anchor, server instantiate cục bộ). Hãy xoá component này.");
                }

                for (int i = 0; i < root.transform.childCount; i++)
                {
                    Transform child = root.transform.GetChild(i);
                    Entry entry = BuildEntry(child, root.transform, report);
                    if (entry == null) report.VisualCount++;
                    else entries.Add(entry);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return entries;
        }

        private static Entry BuildEntry(Transform child, Transform root, Report report)
        {
            NetworkObject directNetworkObject = child.GetComponent<NetworkObject>();
            GameObject sourcePrefab = ResolveSourcePrefab(child.gameObject, directNetworkObject, report);

            // Không phải station (visual thuần) → giữ nguyên.
            if (sourcePrefab == null && directNetworkObject == null) return null;
            if (sourcePrefab == null) return null;

            NetworkObject sourceNetworkObject = sourcePrefab.GetComponent<NetworkObject>();
            if (sourceNetworkObject == null)
            {
                report.Errors.Add($"'{child.name}': prefab nguồn '{sourcePrefab.name}' không có NetworkObject ở root. " +
                                  "Khôi phục NetworkObject cho prefab đó rồi chạy lại.");
                return null;
            }

            if (sourceNetworkObject.GetComponentsInChildren<NetworkObject>(true).Length > 1)
            {
                report.Warnings.Add($"'{child.name}': prefab '{sourcePrefab.name}' có nhiều hơn 1 NetworkObject " +
                                    "(NGO không cho network prefab lồng network prefab).");
            }

            if (sourceNetworkObject.PrefabIdHash == 0)
            {
                report.Warnings.Add($"'{sourceNetworkObject.name}': GlobalObjectIdHash = 0 — asset chưa được Unity sinh hash " +
                                    "(thường do sửa YAML ngoài Editor). Mở prefab rồi lưu lại, hoặc Reimport asset.");
            }

            Entry entry = new Entry
            {
                Path = AnimationUtility.CalculateTransformPath(child, root),
                Name = child.name,
                LocalPosition = child.localPosition,
                LocalRotation = child.localRotation,
                LocalScale = child.localScale,
                ActiveSelf = child.gameObject.activeSelf,
                Layer = child.gameObject.layer,
                SiblingIndex = child.GetSiblingIndex(),
                SourcePrefab = sourcePrefab,
                ResolvedPrefab = sourcePrefab,
            };

            CollectOverrides(child.gameObject, entry, report);
            return entry;
        }

        private static GameObject ResolveSourcePrefab(GameObject instance, NetworkObject directNetworkObject, Report report)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(instance);
            if (source != null)
            {
                string path = AssetDatabase.GetAssetPath(source);
                if (!string.IsNullOrEmpty(path) && path.EndsWith(".prefab"))
                {
                    GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (asset != null) return asset;
                }
            }

            // Instance không còn trỏ tới prefab (inline trong layout) → dò theo hash, rồi tới tên.
            if (directNetworkObject != null)
            {
                GameObject byHash = FindPrefabByHash(directNetworkObject.PrefabIdHash);
                if (byHash != null)
                {
                    report.Actions.Add($"'{instance.name}': object đặt trực tiếp trong layout, dò ra prefab nguồn theo hash " +
                                       $"→ {AssetDatabase.GetAssetPath(byHash)}");
                    return byHash;
                }
            }

            if (directNetworkObject != null)
            {
                report.Errors.Add($"'{instance.name}': không dò được prefab nguồn cho NetworkObject đặt trực tiếp trong layout. " +
                                  "Hãy thay node này bằng đúng prefab station rồi chạy lại.");
            }

            return null;
        }

        private static GameObject FindPrefabByHash(uint hash)
        {
            if (hash == 0) return null;

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                NetworkObject networkObject = prefab.GetComponent<NetworkObject>();
                if (networkObject != null && networkObject.PrefabIdHash == hash) return prefab;
            }

            return null;
        }

        private static void CollectOverrides(GameObject instance, Entry entry, Report report)
        {
            if (Mathf.Abs(entry.LocalScale.x - 1f) > 1e-4f ||
                Mathf.Abs(entry.LocalScale.y - 1f) > 1e-4f ||
                Mathf.Abs(entry.LocalScale.z - 1f) > 1e-4f)
            {
                entry.HasScaleOverride = true;
                entry.NeedsVariant = true;
            }

            if (!PrefabUtility.IsPartOfPrefabInstance(instance)) return;

            // Override không chỉ nằm ở instance root: ví dụ PlateSpawnerNetworkAdapter._isSpawn của
            // CounterTop còn có bản trên object con HoldPoint. Quét cả cây, không thì variant thiếu
            // override và station đổi hành vi trong im lặng.
            foreach (Transform node in instance.GetComponentsInChildren<Transform>(true))
            {
                PropertyModification[] modifications = PrefabUtility.GetPropertyModifications(node.gameObject);
                if (modifications == null)
                {
                    if (node == instance.transform)
                    {
                        report.Warnings.Add($"'{entry.Name}': không đọc được property modification (PrefabUtility). " +
                                            "Override ngoài transform (nếu có) sẽ bị bỏ qua.");
                    }

                    continue;
                }

                string nodePath = node == instance.transform
                    ? string.Empty
                    : AnimationUtility.CalculateTransformPath(node, instance.transform);

                foreach (PropertyModification modification in modifications)
                {
                    if (IsIgnoredProperty(modification.propertyPath)) continue;
                    entry.Overrides.Add(new Override { NodePath = nodePath, Modification = modification });
                    entry.NeedsVariant = true;
                }
            }

            CollectStructuralChanges(instance, entry, report);
        }

        /// <summary>
        /// Thêm/bớt component so với prefab gốc không thể mang sang bằng property override, mà kiến trúc
        /// anchor thì luôn spawn từ prefab gốc. Báo lỗi thay vì âm thầm đổi hành vi của station.
        /// </summary>
        private static void CollectStructuralChanges(GameObject instance, Entry entry, Report report)
        {
            foreach (Transform node in instance.GetComponentsInChildren<Transform>(true))
            {
                string nodePath = node == instance.transform
                    ? string.Empty
                    : AnimationUtility.CalculateTransformPath(node, instance.transform);

                foreach (RemovedComponent removed in PrefabUtility.GetRemovedComponents(node.gameObject))
                {
                    string type = removed.assetComponent != null ? removed.assetComponent.GetType().Name : "(component)";
                    report.Errors.Add($"'{entry.Name}{DescribeNode(nodePath)}': instance đã xoá component '{type}' so với prefab gốc. " +
                                      "Anchor luôn spawn prefab gốc nên không thể bỏ component — hãy tạo prefab riêng rồi chạy lại.");
                }

                foreach (AddedComponent added in PrefabUtility.GetAddedComponents(node.gameObject))
                {
                    string type = added.instanceComponent != null ? added.instanceComponent.GetType().Name : "(component)";
                    report.Errors.Add($"'{entry.Name}{DescribeNode(nodePath)}': instance có thêm component '{type}' không có trong prefab gốc. " +
                                      "Hãy tạo prefab riêng cho station này rồi chạy lại.");
                }
            }
        }

        private static string DescribeNode(string nodePath)
        {
            return string.IsNullOrEmpty(nodePath) ? string.Empty : "/" + nodePath;
        }

        private static bool IsIgnoredProperty(string path)
        {
            if (string.IsNullOrEmpty(path)) return true;

            // Transform + metadata của instance: anchor tự giữ, không cần variant.
            if (path == "m_Name" || path == "m_IsActive" || path == "m_Layer" || path == "m_TagString") return true;
            if (path == "m_ConstrainProportionsScale") return true;
            if (path == "GlobalObjectIdHash" || path == "InScenePlacedSourceGlobalObjectIdHash") return true;

            return path.StartsWith("m_LocalPosition") ||
                   path.StartsWith("m_LocalRotation") ||
                   path.StartsWith("m_LocalScale") ||
                   path.StartsWith("m_LocalEulerAnglesHint") ||
                   path.StartsWith("m_RootOrder") ||
                   path.StartsWith("m_Children") ||
                   path.StartsWith("m_Father");
        }

        private static void ReportVariantPlan(List<Entry> entries, Report report, Options options)
        {
            foreach (Entry entry in entries)
            {
                if (!entry.NeedsVariant)
                {
                    report.Actions.Add($"'{entry.Name}' → anchor dùng prefab gốc '{entry.SourcePrefab.name}'");
                    continue;
                }

                if (entry.Overrides.Count == 0 && !entry.HasScaleOverride)
                {
                    report.Actions.Add($"'{entry.Name}' → anchor dùng prefab gốc '{entry.SourcePrefab.name}'");
                    continue;
                }

                string summary = Summarize(entry);
                if (options.CreateVariants)
                {
                    report.Actions.Add($"'{entry.Name}' → tạo variant cho '{entry.SourcePrefab.name}' ({summary})");
                }
                else
                {
                    report.Warnings.Add($"'{entry.Name}': có override ({summary}) nhưng CreateVariants = false — " +
                                        "override sẽ MẤT nếu convert.");
                }
            }
        }

        private static string Summarize(Entry entry)
        {
            List<string> parts = new List<string>();
            foreach (Override over in entry.Overrides)
            {
                string where = string.IsNullOrEmpty(over.NodePath) ? string.Empty : over.NodePath + ".";
                parts.Add($"{where}{over.Modification.propertyPath} = {over.Modification.value}");
            }

            if (entry.HasScaleOverride) parts.Add($"localScale = {entry.LocalScale}");
            return string.Join(", ", parts);
        }

        // ---------------------------------------------------------------- pass 2: tạo variant

        private static GameObject CreateVariant(Entry entry, Report report, Options options, VariantCache cache)
        {
            string signature = BuildSignature(entry);
            if (cache.BySignature.TryGetValue(signature, out GameObject cached) && cached != null)
            {
                return cached;
            }

            string sourcePath = entry.SourcePath;
            string directory = Path.GetDirectoryName(sourcePath);
            if (string.IsNullOrEmpty(directory)) directory = "Assets";
            directory = directory.Replace('\\', '/');

            string baseName = Path.GetFileNameWithoutExtension(sourcePath);
            string stem = $"{directory}/{baseName}_{BuildSuffix(entry)}";
            string variantPath = $"{stem}.prefab";
            int index = 1;
            while (cache.SignatureByPath.TryGetValue(variantPath, out string owner) && owner != signature)
            {
                index++;
                variantPath = $"{stem}_{index}.prefab";
            }

            bool existed = AssetDatabase.LoadAssetAtPath<GameObject>(variantPath) != null;

            UnityEngine.SceneManagement.Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject saved = null;
            try
            {
                GameObject copy = PrefabUtility.InstantiatePrefab(entry.SourcePrefab, previewScene) as GameObject;
                if (copy == null)
                {
                    report.Errors.Add($"'{entry.Name}': không instantiate được '{entry.SourcePrefab.name}' để tạo variant.");
                    return null;
                }

                // Anchor quyết định vị trí/xoay; variant chỉ mang phần khác biệt về hành vi.
                // Scale thì bắt buộc phải nằm trong prefab: NGO chỉ gửi position/rotation khi spawn,
                // nên set scale sau khi spawn sẽ lệch giữa host và client.
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.identity;
                if (entry.HasScaleOverride) copy.transform.localScale = entry.LocalScale;

                ApplyOverrides(copy, entry, report);
                saved = PrefabUtility.SaveAsPrefabAsset(copy, variantPath);
                Object.DestroyImmediate(copy);
            }
            catch (System.Exception exception)
            {
                report.Errors.Add($"'{entry.Name}': lỗi khi tạo variant — {exception.Message}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }

            if (saved == null)
            {
                report.Errors.Add($"'{entry.Name}': không lưu được variant tại {variantPath}");
                return null;
            }

            report.VariantCount++;
            report.Actions.Add(existed
                ? $"Cập nhật variant (file do converter sinh): {variantPath}"
                : $"Tạo variant: {variantPath}");

            cache.BySignature[signature] = saved;
            cache.SignatureByPath[variantPath] = signature;
            EnsureRegistered(saved, report, options);
            return saved;
        }

        /// <summary>Dấu vân tay của override set: hai instance cùng signature dùng chung một variant.</summary>
        private static string BuildSignature(Entry entry)
        {
            StringBuilder sb = new StringBuilder(entry.SourcePath);
            if (entry.HasScaleOverride) sb.Append("|scale=").Append(entry.LocalScale);

            foreach (Override over in entry.Overrides)
            {
                sb.Append('|').Append(over.NodePath).Append(':').Append(over.Modification.propertyPath)
                  .Append('=').Append(over.Modification.value);

                if (over.Modification.objectReference != null)
                {
                    sb.Append('@').Append(AssetDatabase.GetAssetPath(over.Modification.objectReference));
                }
            }

            return sb.ToString();
        }

        private static string BuildSuffix(Entry entry)
        {
            List<string> parts = new List<string>();
            foreach (Override over in entry.Overrides)
            {
                AddPart(parts, SanitizeName(LastSegment(over.Modification.propertyPath)));
                if (!string.IsNullOrEmpty(over.NodePath))
                {
                    // Cùng một field có thể bị override trên nhiều node (root + HoldPoint): nêu tên node
                    // để tên variant nói rõ nó mang những gì.
                    AddPart(parts, SanitizeName(LastSegment(over.NodePath)));
                }
            }

            if (entry.HasScaleOverride) AddPart(parts, "scale");
            return parts.Count == 0 ? "Variant" : string.Join("_", parts);
        }

        private static void AddPart(List<string> parts, string part)
        {
            if (!string.IsNullOrEmpty(part) && !parts.Contains(part)) parts.Add(part);
        }

        private static string LastSegment(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            int dot = path.LastIndexOf('.');
            return dot >= 0 ? path.Substring(dot + 1) : path;
        }

        private static string SanitizeName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;

            StringBuilder sb = new StringBuilder(raw.Length);
            foreach (char c in raw)
            {
                sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            }

            string result = sb.ToString().Trim('_');
            if (result.Length > 1 && result[0] == 'm' && result[1] == '_') result = result.Substring(2);
            return result;
        }

        private static void ApplyOverrides(GameObject instance, Entry entry, Report report)
        {
            foreach (Override over in entry.Overrides)
            {
                GameObject node = ResolveNode(instance, over.NodePath);
                if (node == null)
                {
                    report.Warnings.Add($"'{entry.Name}': variant không có node '{over.NodePath}' — " +
                                        $"bỏ qua {over.Modification.propertyPath}.");
                    continue;
                }

                Component target = ResolveInstanceComponent(node, over.Modification.target);
                if (target == null)
                {
                    report.Warnings.Add($"'{entry.Name}': không tìm thấy component đích cho " +
                                        $"{over.Modification.propertyPath} — bỏ qua.");
                    continue;
                }

                SerializedObject serialized = new SerializedObject(target);
                SerializedProperty property = serialized.FindProperty(over.Modification.propertyPath);
                if (property == null)
                {
                    report.Warnings.Add($"'{entry.Name}': không tìm thấy field {over.Modification.propertyPath} trên " +
                                        $"{target.GetType().Name} — bỏ qua.");
                    continue;
                }

                if (TryAssign(property, over.Modification, report, entry))
                {
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static GameObject ResolveNode(GameObject instanceRoot, string nodePath)
        {
            if (string.IsNullOrEmpty(nodePath)) return instanceRoot;
            Transform node = instanceRoot.transform.Find(nodePath);
            return node != null ? node.gameObject : null;
        }

        /// <summary>
        /// Override ghi trên component của prefab gốc; bản copy có component tương ứng theo đúng thứ tự
        /// trong cùng một GameObject, nên khớp theo index của cùng loại component.
        /// </summary>
        private static Component ResolveInstanceComponent(GameObject instanceNode, Object sourceTarget)
        {
            Component sourceComponent = sourceTarget as Component;
            if (sourceComponent == null) return null;

            System.Type type = sourceComponent.GetType();
            Component[] sourceSameType = sourceComponent.gameObject.GetComponents(type);
            int index = -1;
            for (int i = 0; i < sourceSameType.Length; i++)
            {
                if (sourceSameType[i] == sourceComponent)
                {
                    index = i;
                    break;
                }
            }

            Component[] instanceSameType = instanceNode.GetComponents(type);
            if (instanceSameType.Length == 0) return null;
            return index >= 0 && index < instanceSameType.Length ? instanceSameType[index] : instanceSameType[0];
        }

        private static bool TryAssign(SerializedProperty property, PropertyModification modification, Report report, Entry entry)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    property.boolValue = modification.value == "1" || modification.value == "true";
                    return true;
                case SerializedPropertyType.Integer:
                    if (int.TryParse(modification.value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
                    {
                        property.intValue = intValue;
                        return true;
                    }
                    break;
                case SerializedPropertyType.Float:
                    if (float.TryParse(modification.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float floatValue))
                    {
                        property.floatValue = floatValue;
                        return true;
                    }
                    break;
                case SerializedPropertyType.String:
                    property.stringValue = modification.value;
                    return true;
                case SerializedPropertyType.Enum:
                    if (int.TryParse(modification.value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int enumValue))
                    {
                        property.enumValueIndex = enumValue;
                        return true;
                    }
                    break;
                case SerializedPropertyType.ObjectReference:
                    property.objectReferenceValue = modification.objectReference;
                    return true;
            }

            report.Warnings.Add($"'{entry.Name}': chưa hỗ trợ override kiểu {property.propertyType} cho " +
                                $"{modification.propertyPath} — hãy đặt giá trị này trong prefab variant bằng tay.");
            return false;
        }

        // ---------------------------------------------------------------- pass 2: ghi anchor

        private static void ApplyEntries(string layoutPath, List<Entry> entries, Report report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(layoutPath);
            bool write = false;
            try
            {
                foreach (Entry entry in entries)
                {
                    Transform child = root.transform.Find(entry.Path);
                    if (child == null)
                    {
                        report.Errors.Add($"'{entry.Path}': không tìm thấy khi ghi (layout bị đổi giữa 2 pass?).");
                        continue;
                    }

                    NetworkObject prefabNetworkObject = entry.ResolvedPrefab.GetComponent<NetworkObject>();
                    if (prefabNetworkObject == null)
                    {
                        report.Errors.Add($"'{entry.Name}': prefab '{entry.ResolvedPrefab.name}' không có NetworkObject ở root.");
                        continue;
                    }

                    int siblingIndex = child.GetSiblingIndex();
                    int layer = child.gameObject.layer;
                    bool active = child.gameObject.activeSelf;
                    Object.DestroyImmediate(child.gameObject);

                    GameObject anchorObject = new GameObject(entry.Name);
                    anchorObject.layer = layer;
                    anchorObject.transform.SetParent(root.transform, false);
                    anchorObject.transform.localPosition = entry.LocalPosition;
                    anchorObject.transform.localRotation = entry.LocalRotation;
                    anchorObject.transform.localScale = Vector3.one;

                    LevelAnchor anchor = anchorObject.AddComponent<LevelAnchor>();
                    anchor.Configure(prefabNetworkObject, Vector3.zero, entry.Name);
                    anchorObject.SetActive(active);

                    int clampedIndex = Mathf.Clamp(siblingIndex, 0, root.transform.childCount - 1);
                    anchorObject.transform.SetSiblingIndex(clampedIndex);

                    report.AnchorCount++;
                    report.Actions.Add($"'{entry.Name}' → anchor '{prefabNetworkObject.transform.root.name}'");
                }

                write = report.AnchorCount > 0;
            }
            finally
            {
                if (write) PrefabUtility.SaveAsPrefabAsset(root, layoutPath);
                PrefabUtility.UnloadPrefabContents(root);
            }

            if (write) AssetDatabase.SaveAssets();
        }

        private static void EnsureRegistered(GameObject prefab, Report report, Options options)
        {
            if (!options.RegisterPrefabs)
            {
                report.Warnings.Add($"'{prefab.name}': CreateVariants/RegisterPrefabs tắt hoặc bạn cần tự thêm vào NetworkPrefabsList.");
                return;
            }

            if (NetworkPrefabRegistration.EnsureRegistered(prefab, out string message))
            {
                report.Actions.Add($"Đăng ký network prefab '{prefab.name}': {message}");
            }
            else
            {
                report.Errors.Add($"'{prefab.name}': không đăng ký được network prefab — {message}. " +
                                  "Client sẽ báo 'NetworkPrefab could not be found' khi spawn.");
            }
        }
    }
}
