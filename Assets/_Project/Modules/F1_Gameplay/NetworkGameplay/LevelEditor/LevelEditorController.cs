// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System;
using System.Collections.Generic;
using System.IO;
using PanicKitchen.Item;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Level editor chạy trong Play Mode của Unity Editor (scene LevelEditor_Scene).
    /// Dựng/sửa level prefab có cấu trúc LevelRoot { Environment, Layout }: chọn, kéo (snap lưới), xoay,
    /// đặt station/env mới từ palette, nhân đôi, xoá, undo/redo, sửa LevelSO rồi Lưu ngược vào prefab.
    ///
    /// Station chỉ là bản sao visual (đã gỡ NetworkObject + script) gắn dưới LevelAnchor để xem/kéo được trong Game view;
    /// bản sao bị gỡ trước khi lưu nên prefab vẫn chỉ chứa dữ liệu anchor như LevelAnchor yêu cầu.
    /// UI dùng IMGUI (công cụ dev, không cần setup scene; project dùng Input System nên input đọc qua Event).
    /// Phần UI nằm ở LevelEditorController.Gui.cs.
    /// </summary>
    public partial class LevelEditorController : MonoBehaviour
    {
        private const string LevelDir = "Assets/_Project/Modules/F3_ItemData/Data/Level/";
        private const string LayoutDir = LevelDir + "Prefab/";
        private const string ProxyName = "__proxy";

        private struct Xf
        {
            public Vector3 pos, scale;
            public Quaternion rot;
            public static Xf Of(Transform t) => new Xf { pos = t.position, rot = t.rotation, scale = t.localScale };
            public void To(Transform t) { t.SetPositionAndRotation(pos, rot); t.localScale = scale; }
            public bool Same(Xf o) => pos == o.pos && rot == o.rot && scale == o.scale;
        }

        private class Cmd { public Action Undo, Redo; }
        private class Entry { public string name, path; public GameObject go; }

        // --- level đang sửa ---
        private LevelSO _level;
        private GameObject _root;
        private Transform _env, _layout, _selected;
        private readonly HashSet<Transform> _placed = new HashSet<Transform>();   // env do palette đặt: luôn là 1 item
        private readonly HashSet<GameObject> _deleted = new HashSet<GameObject>(); // xoá = tắt, huỷ thật khi lưu (để undo được)
        private readonly Stack<Cmd> _undo = new Stack<Cmd>(), _redo = new Stack<Cmd>();

        // --- catalog ---
        private List<LevelSO> _levels = new List<LevelSO>();
        private List<DishSO> _dishes = new List<DishSO>();
        private readonly List<Entry> _stations = new List<Entry>();
        private readonly List<Entry> _envPieces = new List<Entry>();

        // --- thiết lập ---
        private float _snap = 1.55f; // Cell của World1LevelBuilder
        private bool _snapOn = true, _lockEnv;
        private string _status = "";

        private Camera _cam;
        private GameObject _holder, _grid;
        private float _gridBuiltFor = -1f;
        private bool _dragging, _panning, _kayKitReady;
        private Plane _dragPlane;
        private Vector3 _dragStartHit, _dragStartPos;
        private Xf _dragBefore;

        private void Awake()
        {
            EnsureCameraAndLight();
            _holder = new GameObject("__proxyHolder");
            _holder.SetActive(false); // Instantiate dưới parent tắt → Awake của script station không chạy
            _holder.transform.SetParent(transform, false);
            LoadCatalogs();
            RebuildGrid();
            if (_levels.Count > 0) Load(_levels[0]);
            else _status = "Không tìm thấy LevelSO nào — tạo level mới ở thanh trên.";
        }

        private void Update()
        {
            if (Mathf.Abs(_gridBuiltFor - _snap) > 0.0001f) RebuildGrid();
        }

        // ================= nạp / lưu =================

        private void LoadCatalogs()
        {
            _levels = FindAssets<LevelSO>();
            _dishes = FindAssets<DishSO>();

            _stations.Clear();
            var seen = new HashSet<GameObject>();
            foreach (NetworkPrefabsList list in NetworkPrefabRegistration.FindAllLists())
            {
                foreach (NetworkPrefab np in list.PrefabList)
                {
                    if (np.Prefab == null || np.Prefab.GetComponent<NetworkObject>() == null || !seen.Add(np.Prefab)) continue;
                    _stations.Add(new Entry { name = np.Prefab.name, path = AssetDatabase.GetAssetPath(np.Prefab), go = np.Prefab });
                }
            }
            _stations.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));

            ReloadEnv();
        }

        private static List<T> FindAssets<T>() where T : UnityEngine.Object
        {
            var result = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }
            result.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            return result;
        }

        private void ReloadEnv()
        {
            _envPieces.Clear();
            string folder = _envFolder.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(folder)) { _status = $"Thư mục env không tồn tại: {folder}"; return; }

            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null) _envPieces.Add(new Entry { name = go.name, path = path, go = go });
            }
            _envPieces.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        }

        private void Load(LevelSO level)
        {
            if (_root != null) DestroyImmediate(_root);
            _placed.Clear(); _deleted.Clear(); _undo.Clear(); _redo.Clear();
            _selected = null;
            _level = level;

            GameObject src = level.levelPrefab;
            if (src == null)
            {
                NewEmptyRoot(level.name);
                _status = $"'{level.name}' chưa có levelPrefab — dựng rồi bấm Lưu để tạo.";
            }
            else
            {
                GameObject clone = Instantiate(src);
                clone.name = src.name;
                LevelRoot lr = clone.GetComponent<LevelRoot>();
                if (lr != null && lr.Environment != null && lr.Layout != null)
                {
                    _root = clone; _env = lr.Environment; _layout = lr.Layout;
                    _status = $"Đã mở '{level.name}'.";
                }
                else
                {
                    UpgradeLegacy(clone, level);
                }
            }

            RebuildProxies();
            FocusAll();
        }

        private void NewEmptyRoot(string name)
        {
            _root = new GameObject(name);
            _env = new GameObject(LevelRoot.EnvironmentName).transform;
            _layout = new GameObject(LevelRoot.LayoutName).transform;
            _env.SetParent(_root.transform, false);
            _layout.SetParent(_root.transform, false);
            _root.AddComponent<LevelRoot>().Configure(_env, _layout);
            PlayerSpawnPoint.EnsureDefaults(_layout); // mỗi level luôn có sẵn 4 vị trí xuất hiện để chỉnh
        }

        // Layout kiểu cũ: anchor nằm trực tiếp dưới root, env lấy từ WorldSO → gom vào 2 nhánh khi lưu.
        private void UpgradeLegacy(GameObject clone, LevelSO level)
        {
            NewEmptyRoot(clone.name);
            while (clone.transform.childCount > 0) clone.transform.GetChild(0).SetParent(_layout, true);
            Destroy(clone);

            GameObject worldEnv = level.world != null ? level.world.environmentPrefab : null;
            if (worldEnv != null)
            {
                GameObject e = Instantiate(worldEnv);
                while (e.transform.childCount > 0) e.transform.GetChild(0).SetParent(_env, true);
                Destroy(e);
            }

            _status = $"'{level.name}' là layout cũ: đã gom sang Environment/Layout (env lấy từ world). Bấm Lưu để ghi.";
        }

        private void Save()
        {
            if (_root == null || _level == null) return;

            string path = _level.levelPrefab != null
                ? AssetDatabase.GetAssetPath(_level.levelPrefab)
                : LayoutDir + "Layout_" + SafeName(_level.name) + ".prefab";

            ClearProxies();
            foreach (GameObject g in _deleted) if (g != null) DestroyImmediate(g);
            _deleted.Clear();

            _root.GetComponent<LevelRoot>().Configure(_env, _layout);
            PlayerSpawnPoint.EnsureDefaults(_layout);
            _root.name = Path.GetFileNameWithoutExtension(path);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(_root, path, out bool ok);

            RebuildProxies();
            if (!ok || saved == null) { _status = $"LỖI: không lưu được {path}."; return; }

            _level.levelPrefab = saved;
            EditorUtility.SetDirty(_level);
            AssetDatabase.SaveAssets();
            _undo.Clear(); _redo.Clear();

            LevelLayoutValidator.Report report = LevelLayoutValidator.Validate(saved);
            if (report.HasErrors) Debug.LogError(report.ToText()); else Debug.Log(report.ToText());
            _status = $"Đã lưu {path} — validator: {(report.HasErrors ? "CÓ LỖI (xem Console)" : "OK")}.";
        }

        private void CreateLevel(string rawName)
        {
            string id = SafeName(rawName);
            if (string.IsNullOrEmpty(id)) { _status = "Tên level trống."; return; }

            string prefabPath = LayoutDir + "Layout_" + id + ".prefab", assetPath = LevelDir + "Level_" + id + ".asset";
            if (File.Exists(prefabPath) || File.Exists(assetPath)) { _status = $"Đã có level '{id}'."; return; }

            NewEmptyRoot("Layout_" + id);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(_root, prefabPath);
            DestroyImmediate(_root);

            var lv = ScriptableObject.CreateInstance<LevelSO>();
            lv.ID = id.ToLowerInvariant();
            lv.levelName = rawName.Trim();
            lv.levelPrefab = prefab;
            lv.world = _level != null ? _level.world : null;
            lv.availableRecipes = new List<DishSO>();
            AssetDatabase.CreateAsset(lv, assetPath);
            if (lv.world != null) { lv.world.levels.Add(lv); EditorUtility.SetDirty(lv.world); }
            AssetDatabase.SaveAssets();

            _levels = FindAssets<LevelSO>();
            Load(lv);
            _status = $"Đã tạo level '{id}' (chưa có trong LevelDatabaseSO — thêm vào chapter để hiện ở Level Select).";
        }

        private static string SafeName(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Trim().Replace(' ', '_');
        }

        // ================= proxy visual của station =================

        private void RebuildProxies()
        {
            foreach (LevelAnchor a in _layout.GetComponentsInChildren<LevelAnchor>(true)) AttachProxy(a);
        }

        private void ClearProxies()
        {
            foreach (LevelAnchor a in _layout.GetComponentsInChildren<LevelAnchor>(true)) RemoveProxy(a.transform);
        }

        private static void RemoveProxy(Transform anchor)
        {
            for (int i = anchor.childCount - 1; i >= 0; i--)
                if (anchor.GetChild(i).name == ProxyName) DestroyImmediate(anchor.GetChild(i).gameObject);
        }

        private void AttachProxy(LevelAnchor anchor)
        {
            RemoveProxy(anchor.transform);
            if (anchor.StationPrefab == null) return;

            GameObject p = Instantiate(anchor.StationPrefab.gameObject, _holder.transform);
            p.name = ProxyName;

            // Gỡ logic: script trước, NetworkObject sau cùng (script có thể RequireComponent nó).
            NetworkObject no = p.GetComponent<NetworkObject>();
            foreach (MonoBehaviour mb in p.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && mb != no) DestroyImmediate(mb);
            if (no != null) DestroyImmediate(no);
            foreach (Rigidbody rb in p.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
            foreach (Collider c in p.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);

            p.transform.SetParent(anchor.transform, false);
            p.transform.localPosition = Vector3.zero;
            p.transform.localRotation = Quaternion.Euler(anchor.RotationOffset);
        }

        // ================= chọn / thao tác =================

        private List<Transform> Items(bool includeLocked)
        {
            var list = new List<Transform>();
            foreach (Transform c in _layout) if (c.gameObject.activeSelf) list.Add(c);
            if (includeLocked || !_lockEnv) CollectEnv(_env, list);
            return list;
        }

        private void CollectEnv(Transform parent, List<Transform> list)
        {
            foreach (Transform c in parent)
            {
                if (!c.gameObject.activeSelf) continue;
                // shortcut: model root = có Renderer ở chính nó hoặc con trực tiếp; nhóm sâu hơn sẽ bị coi là container. Palette đặt thì luôn là item.
                if (_placed.Contains(c) || IsModelRoot(c) || c.childCount == 0) list.Add(c);
                else CollectEnv(c, list);
            }
        }

        private static bool IsModelRoot(Transform t)
        {
            if (t.GetComponent<Renderer>() != null) return true;
            foreach (Transform k in t) if (k.GetComponent<Renderer>() != null) return true;
            return false;
        }

        private static Bounds BoundsOf(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 0.5f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private Ray ScreenRay(Vector2 guiPos) => _cam.ScreenPointToRay(new Vector3(guiPos.x, Screen.height - guiPos.y, 0f));

        private Transform Pick(Ray ray)
        {
            Transform best = null;
            float bestDist = float.MaxValue;
            foreach (Transform t in Items(false))
            {
                if (BoundsOf(t).IntersectRay(ray, out float d) && d < bestDist) { bestDist = d; best = t; }
            }
            return best;
        }

        private void Select(Transform t) => _selected = t;

        private void Push(Action undo, Action redo)
        {
            _undo.Push(new Cmd { Undo = undo, Redo = redo });
            _redo.Clear();
        }

        private void PushTransform(Transform t, Xf before)
        {
            Xf after = Xf.Of(t);
            if (before.Same(after)) return;
            Push(() => before.To(t), () => after.To(t));
        }

        private void DoUndo() { if (_undo.Count == 0) return; Cmd c = _undo.Pop(); c.Undo(); _redo.Push(c); }
        private void DoRedo() { if (_redo.Count == 0) return; Cmd c = _redo.Pop(); c.Redo(); _undo.Push(c); }

        private void SetPresent(GameObject go, bool present)
        {
            go.SetActive(present);
            if (present) _deleted.Remove(go); else _deleted.Add(go);
            if (!present && _selected == go.transform) _selected = null;
        }

        private void RegisterCreated(params GameObject[] gos)
        {
            Push(() => { foreach (GameObject g in gos) SetPresent(g, false); },
                 () => { foreach (GameObject g in gos) SetPresent(g, true); });
            Select(gos[gos.Length - 1].transform);
        }

        private void DeleteSelected()
        {
            if (_selected == null) return;
            GameObject go = _selected.gameObject;
            SetPresent(go, false);
            Push(() => SetPresent(go, true), () => SetPresent(go, false));
        }

        private void RotateSelected(float deg)
        {
            if (_selected == null) return;
            Xf before = Xf.Of(_selected);
            _selected.Rotate(0f, deg, 0f, Space.World);
            PushTransform(_selected, before);
        }

        private void Nudge(Vector3 delta)
        {
            if (_selected == null) return;
            Xf before = Xf.Of(_selected);
            _selected.position += delta;
            PushTransform(_selected, before);
        }

        private GameObject CloneAt(Transform src, Vector3 offset)
        {
            GameObject clone = Instantiate(src.gameObject, src.parent);
            clone.name = src.name;
            RemoveProxy(clone.transform);
            clone.transform.position = src.position + offset;
            LevelAnchor a = clone.GetComponent<LevelAnchor>();
            if (a != null) AttachProxy(a);
            if (_placed.Contains(src)) _placed.Add(clone.transform);
            return clone;
        }

        private void DuplicateSelected()
        {
            if (_selected == null) return;
            RegisterCreated(CloneAt(_selected, Vector3.right * Mathf.Max(_snap, 0.1f)));
        }

        private void ArraySelected(int nx, int nz, float stepX, float stepZ)
        {
            if (_selected == null || nx * nz <= 1) return;
            var made = new List<GameObject>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    if (i != 0 || j != 0) made.Add(CloneAt(_selected, new Vector3(i * stepX, 0f, j * stepZ)));
            RegisterCreated(made.ToArray());
        }

        private void PlaceStation(Entry e)
        {
            var go = new GameObject($"{e.name}_{_layout.childCount}");
            go.transform.SetParent(_layout, false);
            go.transform.position = SnapPoint(GroundCenter());
            LevelAnchor a = go.AddComponent<LevelAnchor>();
            a.Configure(e.go.GetComponent<NetworkObject>());
            AttachProxy(a);
            RegisterCreated(go);
        }

        private void PlaceEnv(Entry e)
        {
            GameObject go = Instantiate(e.go, _env);
            go.name = e.name;
            if (e.path.StartsWith(KayKitVisualSwapper.FbxDir, StringComparison.Ordinal))
            {
                if (!_kayKitReady) { KayKitVisualSwapper.EnsureMaterials(); _kayKitReady = true; }
                foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
                KayKitVisualSwapper.ApplyMaterial(go);
                go.transform.localScale = Vector3.one * KayKitVisualSwapper.ItemScale;
            }
            go.transform.position = SnapPoint(GroundCenter());
            _placed.Add(go.transform);
            RegisterCreated(go);
        }

        private Vector3 GroundCenter()
        {
            Ray r = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            return new Plane(Vector3.up, Vector3.zero).Raycast(r, out float d) ? r.GetPoint(d) : Vector3.zero;
        }

        private Vector3 SnapPoint(Vector3 p)
        {
            if (!_snapOn || _snap < 0.001f) return p;
            return new Vector3(Mathf.Round(p.x / _snap) * _snap, 0f, Mathf.Round(p.z / _snap) * _snap);
        }

        // ================= camera / lưới =================

        private void EnsureCameraAndLight()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var camGo = new GameObject("LevelEditorCamera") { tag = "MainCamera" };
                _cam = camGo.AddComponent<Camera>();
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0.16f, 0.18f, 0.22f);
                _cam.farClipPlane = 300f;
            }

            if (FindFirstObjectByType<Light>() == null)
            {
                var l = new GameObject("LevelEditorLight").AddComponent<Light>();
                l.type = LightType.Directional;
                l.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }

        private void FocusAll()
        {
            Renderer[] rs = _root.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { FocusPoint(Vector3.zero, 10f); return; }
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            FocusPoint(b.center, Mathf.Max(b.size.x, b.size.z) * 0.9f + 6f);
        }

        private void FocusPoint(Vector3 center, float dist)
        {
            _cam.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
            _cam.transform.position = center - _cam.transform.forward * dist;
        }

        private void RebuildGrid()
        {
            _gridBuiltFor = _snap;
            if (_grid != null) Destroy(_grid);
            if (_snap < 0.05f) return;

            const int half = 40;
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var idx = new List<int>();
            for (int i = -half; i <= half; i++)
            {
                Color c = i == 0 ? new Color(1f, 1f, 1f, 0.55f) : new Color(1f, 1f, 1f, 0.14f);
                float p = i * _snap, e = half * _snap;
                verts.Add(new Vector3(p, 0.04f, -e)); verts.Add(new Vector3(p, 0.04f, e));
                verts.Add(new Vector3(-e, 0.04f, p)); verts.Add(new Vector3(e, 0.04f, p));
                for (int k = 0; k < 4; k++) cols.Add(c);
            }
            for (int i = 0; i < verts.Count; i++) idx.Add(i);

            var mesh = new Mesh { name = "LevelEditorGrid" };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetIndices(idx, MeshTopology.Lines, 0);

            _grid = new GameObject("LevelEditorGrid");
            _grid.transform.SetParent(transform, false);
            _grid.AddComponent<MeshFilter>().sharedMesh = mesh;
            _grid.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        }
    }
}
