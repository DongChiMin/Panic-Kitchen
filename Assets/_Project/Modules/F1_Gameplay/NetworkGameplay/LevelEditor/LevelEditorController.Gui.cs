// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.Globalization;
using PanicKitchen.Item;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    // UI + input của LevelEditorController (IMGUI; input đọc qua Event vì project chỉ bật Input System).
    public partial class LevelEditorController
    {
        private const float TopH = 36f, LeftW = 250f, RightW = 290f;

        private string _envFolder = KayKitVisualSwapper.FbxDir;
        private int _tab;
        private string _search = "", _newLevelName = "", _levelFilter = "";
        private bool _showLevels, _showNewLevel, _showRecipes;
        private Vector2 _leftScroll, _rightScroll, _levelScroll;
        private int _arrNx = 3, _arrNz = 1;
        private float _arrSx = 1.55f, _arrSz = 1.55f;
        private readonly Dictionary<string, string> _buf = new Dictionary<string, string>();

        private Rect TopRect => new Rect(0, 0, Screen.width, TopH);
        private Rect LeftRect => new Rect(0, TopH, LeftW, Screen.height - TopH - 22);
        private Rect RightRect => new Rect(Screen.width - RightW, TopH, RightW, Screen.height - TopH - 22);
        private bool OverUi(Vector2 p) => TopRect.Contains(p) || LeftRect.Contains(p) || RightRect.Contains(p) || (_showLevels && LevelListRect.Contains(p));
        private Rect LevelListRect => new Rect(8, TopH, 300, Mathf.Min(360, Screen.height - TopH - 30));
        private static bool Typing => !string.IsNullOrEmpty(GUI.GetNameOfFocusedControl());

        private void OnGUI()
        {
            if (_root == null) return;

            HandleEvents();
            DrawSelectionOutline();

            DrawTopBar();
            DrawLeftPanel();
            DrawRightPanel();
            DrawStatus();
        }

        // ================= input =================

        private void HandleEvents()
        {
            Event e = Event.current;

            if (e.type == EventType.ScrollWheel && !OverUi(e.mousePosition))
            {
                Ray r = ScreenRay(e.mousePosition);
                float k = Mathf.Max(0.5f, _cam.transform.position.y * 0.1f);
                _cam.transform.position += r.direction * (-e.delta.y * k);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && !OverUi(e.mousePosition))
            {
                GUI.FocusControl(null);
                if (e.button == 0)
                {
                    Select(Pick(ScreenRay(e.mousePosition)));
                    if (_selected != null) BeginDrag(e.mousePosition);
                }
                else _panning = true;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag)
            {
                if (_dragging) { Drag(e.mousePosition); e.Use(); }
                else if (_panning) { Pan(e); e.Use(); }
            }
            else if (e.type == EventType.MouseUp)
            {
                if (_dragging && _selected != null) PushTransform(_selected, _dragBefore);
                _dragging = _panning = false;
            }
            else if (e.type == EventType.KeyDown && !Typing)
            {
                HandleKey(e);
            }
        }

        private void BeginDrag(Vector2 mp)
        {
            _dragPlane = new Plane(Vector3.up, _selected.position);
            Ray r = ScreenRay(mp);
            if (!_dragPlane.Raycast(r, out float d)) return;
            _dragStartHit = r.GetPoint(d);
            _dragStartPos = _selected.position;
            _dragBefore = Xf.Of(_selected);
            _dragging = true;
        }

        private void Drag(Vector2 mp)
        {
            Ray r = ScreenRay(mp);
            if (_selected == null || !_dragPlane.Raycast(r, out float d)) return;
            Vector3 delta = r.GetPoint(d) - _dragStartHit;
            if (_snapOn && _snap > 0.001f)
            {
                delta.x = Mathf.Round(delta.x / _snap) * _snap; // snap theo độ lệch → giữ nguyên căn lệch ban đầu của vật
                delta.z = Mathf.Round(delta.z / _snap) * _snap;
            }
            _selected.position = _dragStartPos + new Vector3(delta.x, 0f, delta.z);
        }

        private void Pan(Event e)
        {
            var ground = new Plane(Vector3.up, Vector3.zero);
            Ray prev = ScreenRay(e.mousePosition - e.delta), cur = ScreenRay(e.mousePosition);
            if (ground.Raycast(prev, out float a) && ground.Raycast(cur, out float b))
                _cam.transform.position += prev.GetPoint(a) - cur.GetPoint(b);
        }

        private void HandleKey(Event e)
        {
            bool ctrl = e.control || e.command;
            float step = e.shift ? 0.1f : Mathf.Max(_snap, 0.1f);
            float pan = Mathf.Max(0.5f, _cam.transform.position.y * 0.06f);
            Vector3 fwd = Vector3.Cross(_cam.transform.right, Vector3.up).normalized, right = _cam.transform.right;
            right.y = 0f; right.Normalize();

            switch (e.keyCode)
            {
                case KeyCode.Z when ctrl: DoUndo(); break;
                case KeyCode.Y when ctrl: DoRedo(); break;
                case KeyCode.Delete: DeleteSelected(); break;
                case KeyCode.Q: RotateSelected(e.shift ? -15f : -90f); break;
                case KeyCode.E: RotateSelected(e.shift ? 15f : 90f); break;
                case KeyCode.C: DuplicateSelected(); break;
                case KeyCode.F: if (_selected != null) FocusPoint(BoundsOf(_selected).center, 8f); else FocusAll(); break;
                case KeyCode.UpArrow: Nudge(Vector3.forward * step); break;
                case KeyCode.DownArrow: Nudge(Vector3.back * step); break;
                case KeyCode.LeftArrow: Nudge(Vector3.left * step); break;
                case KeyCode.RightArrow: Nudge(Vector3.right * step); break;
                case KeyCode.W: _cam.transform.position += fwd * pan; break;
                case KeyCode.S: _cam.transform.position -= fwd * pan; break;
                case KeyCode.A: _cam.transform.position -= right * pan; break;
                case KeyCode.D: _cam.transform.position += right * pan; break;
                default: return;
            }
            e.Use();
        }

        // ================= vẽ =================

        private void DrawSelectionOutline()
        {
            if (_selected == null || Event.current.type != EventType.Repaint) return;

            Bounds b = BoundsOf(_selected);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 s = _cam.WorldToScreenPoint(c);
                if (s.z <= 0f) return;
                Vector2 g = new Vector2(s.x, Screen.height - s.y);
                min = Vector2.Min(min, g); max = Vector2.Max(max, g);
            }

            Color old = GUI.color;
            GUI.color = new Color(1f, 0.85f, 0.1f);
            const float w = 2f;
            GUI.DrawTexture(new Rect(min.x, min.y, max.x - min.x, w), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(min.x, max.y - w, max.x - min.x, w), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(min.x, min.y, w, max.y - min.y), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(max.x - w, min.y, w, max.y - min.y), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void DrawStatus()
        {
            GUI.Box(new Rect(0, Screen.height - 22, Screen.width, 22), "");
            GUI.Label(new Rect(8, Screen.height - 22, Screen.width - 16, 22),
                $"{_status}   |   Kéo: di chuyển · RMB kéo: pan · cuộn: zoom · WASD: pan · Q/E: xoay · C: nhân đôi · Del: xoá · F: focus · mũi tên: nhích · Ctrl+Z/Y");
        }

        private void DrawTopBar()
        {
            GUILayout.BeginArea(TopRect, GUI.skin.box);
            GUILayout.BeginHorizontal();

            if (GUILayout.Button($"Level: {(_level != null ? _level.name : "-")} ▾", GUILayout.Width(200))) _showLevels = !_showLevels;
            if (GUILayout.Button("Lưu", GUILayout.Width(60))) Save();
            if (GUILayout.Button("Kiểm tra", GUILayout.Width(70))) ValidateNow();
            GUI.enabled = _undo.Count > 0;
            if (GUILayout.Button("Undo", GUILayout.Width(55))) DoUndo();
            GUI.enabled = _redo.Count > 0;
            if (GUILayout.Button("Redo", GUILayout.Width(55))) DoRedo();
            GUI.enabled = true;
            if (GUILayout.Button("Focus", GUILayout.Width(55))) FocusAll();

            GUILayout.Space(12);
            _snapOn = GUILayout.Toggle(_snapOn, "Snap", GUILayout.Width(55));
            _snap = Mathf.Max(0.05f, FloatField("", _snap, "snap", 55));
            _lockEnv = GUILayout.Toggle(_lockEnv, "Khóa env", GUILayout.Width(80));

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("+ Level mới", GUILayout.Width(90))) _showNewLevel = !_showNewLevel;
            if (_showNewLevel)
            {
                _newLevelName = Text("newlevel", _newLevelName, 130);
                if (GUILayout.Button("Tạo", GUILayout.Width(45))) { CreateLevel(_newLevelName); _showNewLevel = false; }
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (!_showLevels) return;
            GUILayout.BeginArea(LevelListRect, GUI.skin.box);
            _levelFilter = Text("levelfilter", _levelFilter, 280);
            _levelScroll = GUILayout.BeginScrollView(_levelScroll);
            foreach (LevelSO lv in _levels)
            {
                if (_levelFilter.Length > 0 && lv.name.IndexOf(_levelFilter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!GUILayout.Button(lv.name, lv == _level ? GUI.skin.box : GUI.skin.button)) continue;
                _showLevels = false;
                if (lv != _level) Load(lv);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void ValidateNow()
        {
            if (_level == null || _level.levelPrefab == null) { _status = "Chưa có prefab trên disk — Lưu trước."; return; }
            LevelLayoutValidator.Report report = LevelLayoutValidator.Validate(_level.levelPrefab);
            if (report.HasErrors) Debug.LogError(report.ToText()); else Debug.Log(report.ToText());
            _status = $"Validator (prefab đã lưu): {(report.HasErrors ? "CÓ LỖI (xem Console)" : "OK")}.";
        }

        private void DrawLeftPanel()
        {
            GUILayout.BeginArea(LeftRect, GUI.skin.box);

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(_tab == 0, "Station", GUI.skin.button)) _tab = 0;
            if (GUILayout.Toggle(_tab == 1, "Env", GUI.skin.button)) _tab = 1;
            GUILayout.EndHorizontal();

            _search = Text("search", _search, LeftW - 24);
            if (_tab == 1)
            {
                GUILayout.BeginHorizontal();
                _envFolder = Text("envfolder", _envFolder, LeftW - 90);
                if (GUILayout.Button("Tải", GUILayout.Width(50))) ReloadEnv();
                GUILayout.EndHorizontal();
            }

            _leftScroll = GUILayout.BeginScrollView(_leftScroll);
            foreach (Entry e in _tab == 0 ? _stations : _envPieces)
            {
                if (_search.Length > 0 && e.name.IndexOf(_search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                GUILayout.BeginHorizontal();
                Texture2D preview = AssetPreview.GetAssetPreview(e.go);
                GUILayout.Box(preview != null ? preview : Texture2D.grayTexture, GUILayout.Width(36), GUILayout.Height(36));
                if (GUILayout.Button(e.name, GUILayout.Height(36)))
                {
                    if (_tab == 0) PlaceStation(e); else PlaceEnv(e);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawRightPanel()
        {
            GUILayout.BeginArea(RightRect, GUI.skin.box);
            _rightScroll = GUILayout.BeginScrollView(_rightScroll);

            DrawSelectionInspector();
            GUILayout.Space(10);
            DrawLevelParams();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawSelectionInspector()
        {
            GUILayout.Label("── Đối tượng chọn ──");
            if (_selected == null) { GUILayout.Label("Click vào vật trong scene để chọn."); return; }

            bool isAnchor = _selected.parent == _layout;
            LevelAnchor anchor = _selected.GetComponent<LevelAnchor>();
            _selected.name = Text("selname", _selected.name, RightW - 30);
            if (anchor != null && anchor.StationPrefab != null) GUILayout.Label($"Station: {anchor.StationPrefab.name}");

            Xf before = Xf.Of(_selected);
            Vector3 p = _selected.position;
            float yaw = _selected.eulerAngles.y;
            float nx = FloatField("X", p.x, "px"), ny = FloatField("Y", p.y, "py"), nz = FloatField("Z", p.z, "pz");
            float nyaw = FloatField("Yaw", yaw, "yaw");
            float ns = isAnchor ? 1f : FloatField("Scale", _selected.localScale.x, "scale");

            bool changed = nx != p.x || ny != p.y || nz != p.z || !Mathf.Approximately(nyaw, yaw) || (!isAnchor && !Mathf.Approximately(ns, _selected.localScale.x));
            if (changed)
            {
                _selected.position = new Vector3(nx, ny, nz);
                _selected.rotation = Quaternion.Euler(_selected.eulerAngles.x, nyaw, _selected.eulerAngles.z);
                if (!isAnchor) _selected.localScale = Vector3.one * ns;
                PushTransform(_selected, before);
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("⟲ -90")) RotateSelected(-90f);
            if (GUILayout.Button("⟳ +90")) RotateSelected(90f);
            if (GUILayout.Button("Nhân đôi")) DuplicateSelected();
            if (GUILayout.Button("Xoá")) DeleteSelected();
            GUILayout.EndHorizontal();

            GUILayout.Label("Lát/nhân bản theo lưới:");
            GUILayout.BeginHorizontal();
            _arrNx = Mathf.Max(1, Mathf.RoundToInt(FloatField("Nx", _arrNx, "arrnx", 40)));
            _arrNz = Mathf.Max(1, Mathf.RoundToInt(FloatField("Nz", _arrNz, "arrnz", 40)));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            _arrSx = FloatField("Sx", _arrSx, "arrsx", 40);
            _arrSz = FloatField("Sz", _arrSz, "arrsz", 40);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Tạo mảng")) ArraySelected(_arrNx, _arrNz, _arrSx, _arrSz);
        }

        private void DrawLevelParams()
        {
            GUILayout.Label("── Thông số level ──");
            if (_level == null) return;

            bool dirty = false;
            string s;
            s = LabeledText("Tên", _level.levelName, "lv_name"); if (s != _level.levelName) { _level.levelName = s; dirty = true; }
            float f;
            f = FloatField("Thời gian (s)", _level.levelDuration, "lv_dur"); if (f != _level.levelDuration) { _level.levelDuration = f; dirty = true; }
            int i;
            i = IntField("Order đồng thời", _level.MaxConcurrentOrders, "lv_ord"); if (i != _level.MaxConcurrentOrders) { _level.MaxConcurrentOrders = i; dirty = true; }
            i = IntField("1 sao", _level.oneStarScore, "lv_s1"); if (i != _level.oneStarScore) { _level.oneStarScore = i; dirty = true; }
            i = IntField("2 sao", _level.twoStarScore, "lv_s2"); if (i != _level.twoStarScore) { _level.twoStarScore = i; dirty = true; }
            i = IntField("3 sao", _level.threeStarScore, "lv_s3"); if (i != _level.threeStarScore) { _level.threeStarScore = i; dirty = true; }
            i = IntField("Thứ tự mở khoá", _level.unlockOrder, "lv_unl"); if (i != _level.unlockOrder) { _level.unlockOrder = i; dirty = true; }

            dirty |= Toggle(ref _level.PlateBeDirty, "Đĩa bẩn");
            dirty |= Toggle(ref _level.isTutorial, "Level hướng dẫn");
            dirty |= Toggle(ref _level.isDebug, "Level debug");

            _showRecipes = GUILayout.Toggle(_showRecipes, $"Công thức ({_level.availableRecipes?.Count ?? 0}) ▾", GUI.skin.button);
            if (_showRecipes)
            {
                _level.availableRecipes = _level.availableRecipes ?? new List<DishSO>();
                foreach (DishSO d in _dishes)
                {
                    bool has = _level.availableRecipes.Contains(d);
                    bool now = GUILayout.Toggle(has, d.name);
                    if (now == has) continue;
                    if (now) _level.availableRecipes.Add(d); else _level.availableRecipes.Remove(d);
                    dirty = true;
                }
            }

            if (dirty) EditorUtility.SetDirty(_level); // ghi xuống disk khi bấm Lưu (AssetDatabase.SaveAssets)
        }

        // ================= helper IMGUI =================

        private static bool Toggle(ref bool value, string label)
        {
            bool n = GUILayout.Toggle(value, label);
            bool changed = n != value;
            value = n;
            return changed;
        }

        private static string Text(string id, string value, float width)
        {
            GUI.SetNextControlName(id);
            return GUILayout.TextField(value, GUILayout.Width(width));
        }

        private string LabeledText(string label, string value, string id)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(110));
            string r = Text(id, value ?? "", 150);
            GUILayout.EndHorizontal();
            return r;
        }

        private int IntField(string label, int v, string id) => Mathf.RoundToInt(FloatField(label, v, id));

        // Giữ chuỗi gõ dở ("1.") khi đang focus, tránh TextField ép về số ngay mỗi phím.
        private float FloatField(string label, float v, string id, float width = 80f)
        {
            GUILayout.BeginHorizontal();
            if (label.Length > 0) GUILayout.Label(label, GUILayout.Width(label.Length > 4 ? 110 : 34));

            bool focus = GUI.GetNameOfFocusedControl() == id;
            string shown = focus && _buf.TryGetValue(id, out string typed) ? typed : v.ToString("0.###", CultureInfo.InvariantCulture);
            GUI.SetNextControlName(id);
            string n = GUILayout.TextField(shown, GUILayout.Width(width));
            if (focus)
            {
                _buf[id] = n;
                if (float.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)) v = parsed;
            }
            else _buf.Remove(id);

            GUILayout.EndHorizontal();
            return v;
        }
    }
}
