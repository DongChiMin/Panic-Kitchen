using System;
using System.Collections.Generic;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.Tutorial
{
    /// <summary>
    /// Hướng dẫn từng bước cho level có <see cref="LevelSO.isTutorial"/>.
    ///
    /// Chỉ QUAN SÁT trạng thái đang có trong scene (không hook/sửa logic gameplay, không NetworkBehaviour):
    /// mỗi máy tự poll và tự hiện prompt, nên cả host lẫn client đều thấy cùng tiến trình vì điều kiện
    /// đọc từ dữ liệu đã đồng bộ (item đang được cầm, trạng thái nguyên liệu, điểm, đĩa bẩn...).
    /// Mỗi bước có thêm "mục tiêu" (vòng tròn + mũi tên nhấp nháy trên vật thể được nhắc tới), mục tiêu đổi theo
    /// việc người chơi đang cầm gì. Level không phải tutorial → component tự tắt.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        private const float PollInterval = 0.25f;
        private const float StepHoldSeconds = 1.2f;
        private const int MaxMarkers = 4;

        private static readonly Color PanelColor = new Color(0.08f, 0.08f, 0.1f, 0.82f);
        private static readonly Color PanelDoneColor = new Color(0.1f, 0.38f, 0.14f, 0.92f);
        private static readonly Color DoneGreen = new Color(0.49f, 1f, 0.49f);
        private static readonly Color CurrentYellow = new Color(1f, 0.82f, 0.25f);
        private static readonly Color PendingGrey = new Color(1f, 1f, 1f, 0.28f);

        [Tooltip("Level dùng khi không có session (debug flow).")]
        [SerializeField] private LevelSO _fallbackLevel;

        private sealed class Step
        {
            public string Text;
            public Func<bool> IsDone;
            /// <summary>Điền các vật thể cần chỉ vào (có thể phụ thuộc đồ người chơi đang cầm). Null = không có mục tiêu.</summary>
            public Action<List<Transform>, Transform> FillTargets;
        }

        private sealed class Marker
        {
            public RectTransform Root;
            public RectTransform Ring;
            public RectTransform Arrow;
            public Transform Target;
            public Renderer[] Renderers;
        }

        private readonly List<Step> _steps = new List<Step>();
        private readonly List<Image> _pips = new List<Image>();
        private readonly List<Marker> _markers = new List<Marker>();
        private readonly List<Transform> _targetBuffer = new List<Transform>();
        private int _index;
        private float _pollTimer;
        private float _holdTimer = -1f;
        private float _finishTimer = -1f;

        private int _scoreAtStart;
        private Vector3 _playerStartPosition;
        private bool _hasPlayerStart;

        private GameObject _panel;
        private RectTransform _panelRect;
        private RectTransform _canvasRect;
        private Image _panelBg;
        private TMP_Text _stepLabel;
        private TMP_Text _body;
        private Camera _camera;

        private static Sprite _ringSprite;
        private static Sprite _arrowSprite;

        private void Start()
        {
            LevelSO level = GameplayLevelSelection.Resolve(_fallbackLevel);
            if (level == null || !level.isTutorial)
            {
                enabled = false;
                return;
            }

            BuildSteps();
            BuildUI();
            ShowStep();
        }

        private void OnDestroy()
        {
            if (_panel != null) Destroy(_panel);
        }

        private void Update()
        {
            AnimatePanel();
            UpdateMarkers();

            if (_finishTimer >= 0f)
            {
                _finishTimer -= Time.unscaledDeltaTime;
                if (_finishTimer < 0f) _panel.SetActive(false);
                return;
            }

            if (_holdTimer >= 0f)
            {
                _holdTimer -= Time.unscaledDeltaTime;
                if (_holdTimer < 0f) Advance();
                return;
            }

            _pollTimer -= Time.unscaledDeltaTime;
            if (_pollTimer > 0f) return;
            _pollTimer = PollInterval;

            if (_index < _steps.Count && _steps[_index].IsDone())
            {
                MarkStepDone();
                return;
            }

            RefreshTargets();
        }

        private void MarkStepDone()
        {
            _holdTimer = StepHoldSeconds;
            _stepLabel.text = $"STEP {_index + 1}/{_steps.Count}  -  DONE!";
            _stepLabel.color = DoneGreen;
            _body.text = "<color=#7CFF7C>" + _steps[_index].Text + "</color>"; // font Lilita không có glyph ✔
            _pips[_index].color = DoneGreen;
            ClearTargets();
        }

        private void Advance()
        {
            _holdTimer = -1f;
            _index++;
            if (_index >= _steps.Count)
            {
                _stepLabel.text = "TUTORIAL COMPLETE";
                _stepLabel.color = DoneGreen;
                _body.text = "Nice work! Finish the remaining orders before time runs out.";
                _finishTimer = 6f;
                return;
            }
            ShowStep();
        }

        private void ShowStep()
        {
            _stepLabel.text = $"TUTORIAL  {_index + 1}/{_steps.Count}";
            _stepLabel.color = CurrentYellow;
            _body.text = _steps[_index].Text;
            _pips[_index].color = CurrentYellow;
            _pollTimer = 0f;
            RefreshTargets();
        }

        // ── Panel animation ─────────────────────────────────────────────────────────

        private void AnimatePanel()
        {
            bool done = _holdTimer >= 0f || _finishTimer >= 0f;
            _panelBg.color = Color.Lerp(_panelBg.color, done ? PanelDoneColor : PanelColor, 12f * Time.unscaledDeltaTime);

            float scale = 1f;
            if (_holdTimer >= 0f)
            {
                float elapsed = StepHoldSeconds - _holdTimer;
                if (elapsed < 0.25f) scale += Mathf.Sin(elapsed / 0.25f * Mathf.PI) * 0.06f; // nảy nhẹ khi hoàn thành bước
            }
            _panelRect.localScale = new Vector3(scale, scale, 1f);
        }

        // ── Target markers (vòng tròn + mũi tên) ────────────────────────────────────

        private void RefreshTargets()
        {
            if (_index >= _steps.Count) return;
            Step step = _steps[_index];
            _targetBuffer.Clear();

            PlayerInputNetworkAdapter player = FindLocalPlayer();
            if (step.FillTargets != null && player != null)
            {
                step.FillTargets(_targetBuffer, player.transform);
                Vector3 origin = player.transform.position;
                _targetBuffer.RemoveAll(t => t == null);
                _targetBuffer.Sort((a, b) =>
                    (a.position - origin).sqrMagnitude.CompareTo((b.position - origin).sqrMagnitude));
            }

            for (int i = 0; i < MaxMarkers; i++)
            {
                Marker marker = GetMarker(i);
                Transform target = i < _targetBuffer.Count ? _targetBuffer[i] : null;
                if (marker.Target != target)
                {
                    marker.Target = target;
                    marker.Renderers = target != null ? target.GetComponentsInChildren<Renderer>() : null;
                }
            }
        }

        private void ClearTargets()
        {
            foreach (Marker marker in _markers)
            {
                marker.Target = null;
                marker.Renderers = null;
                marker.Root.gameObject.SetActive(false);
            }
        }

        private void UpdateMarkers()
        {
            if (_camera == null) _camera = Camera.main;
            float t = Time.unscaledTime;

            foreach (Marker marker in _markers)
            {
                bool visible = marker.Target != null && marker.Target.gameObject.activeInHierarchy && _camera != null;
                if (visible)
                {
                    Bounds bounds = GetBounds(marker);
                    Vector3 center = _camera.WorldToScreenPoint(bounds.center);
                    Vector3 top = _camera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y + 0.15f, bounds.center.z));
                    visible = center.z > 0f;
                    if (visible)
                    {
                        marker.Ring.anchoredPosition = ToCanvas(center);
                        float pulse = 1f + 0.15f * Mathf.Sin(t * 4f);
                        marker.Ring.localScale = new Vector3(pulse, pulse, 1f);
                        marker.Arrow.anchoredPosition = ToCanvas(top) + new Vector2(0f, 45f + 12f * Mathf.Sin(t * 5f));
                    }
                }
                if (marker.Root.gameObject.activeSelf != visible) marker.Root.gameObject.SetActive(visible);
            }
        }

        private static Bounds GetBounds(Marker marker)
        {
            bool has = false;
            Bounds bounds = new Bounds(marker.Target.position, Vector3.zero);
            if (marker.Renderers != null)
            {
                foreach (Renderer r in marker.Renderers)
                {
                    if (r == null || !r.enabled) continue;
                    if (!has) { bounds = r.bounds; has = true; }
                    else bounds.Encapsulate(r.bounds);
                }
            }
            return bounds;
        }

        private Vector2 ToCanvas(Vector3 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPoint, null, out Vector2 local);
            return local;
        }

        private Marker GetMarker(int i)
        {
            while (_markers.Count <= i) _markers.Add(CreateMarker());
            return _markers[i];
        }

        private Marker CreateMarker()
        {
            var rootGo = new GameObject("TargetMarker", typeof(RectTransform));
            rootGo.transform.SetParent(_canvasRect, false);
            var root = (RectTransform)rootGo.transform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;
            rootGo.SetActive(false);

            var ring = CreateImage(root, "Ring", GetRingSprite(), new Vector2(150f, 150f), new Color(1f, 0.85f, 0.2f, 0.95f));
            var arrow = CreateImage(root, "Arrow", GetArrowSprite(), new Vector2(54f, 54f), new Color(1f, 0.85f, 0.2f, 1f));
            return new Marker { Root = root, Ring = ring, Arrow = arrow };
        }

        private static RectTransform CreateImage(Transform parent, string name, Sprite sprite, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static Sprite GetRingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.88f) / 0.08f);
                if (d < 0.88f) a = Mathf.Max(a, 0.14f); // lớp phủ mờ bên trong vòng
                if (d > 1f) a = 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return _ringSprite;
        }

        // Tam giác chĩa xuống.
        private static Sprite GetArrowSprite()
        {
            if (_arrowSprite != null) return _arrowSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float s = (y / (n - 1f)) - Mathf.Abs(x - c) / c; // >0 = bên trong tam giác (đỉnh ở đáy)
                float a = Mathf.Clamp01(s * 12f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            _arrowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return _arrowSprite;
        }

        // ── Steps ───────────────────────────────────────────────────────────────────

        private static void AddAll<T>(List<Transform> into) where T : Component
        {
            foreach (T c in FindObjectsByType<T>(FindObjectsSortMode.None)) into.Add(c.transform);
        }

        private void BuildSteps()
        {
            _steps.Add(new Step
            {
                Text = "Use <b>W A S D</b> to move around the kitchen.",
                IsDone = () =>
                {
                    PlayerInputNetworkAdapter player = FindLocalPlayer();
                    if (player == null) return false;
                    if (!_hasPlayerStart)
                    {
                        _playerStartPosition = player.transform.position;
                        _hasPlayerStart = true;
                        return false;
                    }
                    return Vector3.Distance(_playerStartPosition, player.transform.position) > 2f;
                }
            });

            _steps.Add(new Step
            {
                Text = "Walk to a crate and press <b>Space</b> to grab an ingredient.",
                IsDone = () =>
                {
                    foreach (IngredientNetworkAdapter ingredient in FindObjectsByType<IngredientNetworkAdapter>(FindObjectsSortMode.None))
                        if (ingredient.IsSpawned && ingredient.IsPickedUp) return true;
                    return false;
                },
                FillTargets = (into, _) => AddAll<IngredientCrateNetworkAdapter>(into)
            });

            _steps.Add(new Step
            {
                Text = "Put it on a <b>Chopping Board</b> with <b>Space</b>, then hold <b>E</b> to chop it.",
                IsDone = () =>
                {
                    foreach (IngredientNetworkAdapter ingredient in FindObjectsByType<IngredientNetworkAdapter>(FindObjectsSortMode.None))
                        if (ingredient.IsSpawned && ingredient.IngredientState == PreparationState.Chopped) return true;
                    return false;
                },
                FillTargets = (into, player) => AddChopTargets(into, player)
            });

            _steps.Add(new Step
            {
                Text = "Pick up a <b>Plate</b> and add the chopped ingredients. Match the order on the top of the screen!",
                IsDone = () =>
                {
                    // Xong khi có đĩa chứa ĐÚNG và ĐỦ một món của level (salad xà lách chỉ 1 nguyên liệu, salad cà chua 2).
                    foreach (PlateNetworkAdapter plate in FindObjectsByType<PlateNetworkAdapter>(FindObjectsSortMode.None))
                        if (plate.IsSpawned && plate.CarryingItems != null && plate.CarryingItems.Count > 0
                            && plate.MatchingRecipe != null && plate.MatchingRecipe.IsContainAll(plate.CarryingItems)) return true;
                    return false;
                },
                FillTargets = (into, player) =>
                {
                    IngredientNetworkAdapter heldIngredient = player.GetComponentInChildren<IngredientNetworkAdapter>();
                    if (heldIngredient != null)
                    {
                        // Đang cầm nguyên liệu: đã thái → đưa vào đĩa; chưa thái → mang tới thớt.
                        if (heldIngredient.IngredientState == PreparationState.Chopped) AddPlates(into, false);
                        else AddAll<ChoppingBoardNetworkAdapter>(into);
                        return;
                    }

                    // Cầm đĩa hoặc tay không: chỉ vào nguyên liệu đã thái còn lại; hết thì chỉ vào bước chuẩn bị tiếp theo.
                    AddChoppedIngredients(into, player);
                    if (into.Count == 0) AddChopTargets(into, player);
                    if (player.GetComponentInChildren<PlateNetworkAdapter>() == null) AddPlates(into, false);
                }
            });

            _steps.Add(new Step
            {
                Text = "Carry the plate to the <b>Delivery Counter</b> and drop it with <b>Space</b>.",
                IsDone = () =>
                {
                    ScoreManager score = ScoreManager.Instance;
                    return score != null && score.CurrentScore > _scoreAtStart;
                },
                FillTargets = (into, player) =>
                {
                    if (player.GetComponentInChildren<PlateNetworkAdapter>() != null) AddAll<DeliveryCounterNetworkAdapter>(into);
                    else AddPlates(into, true); // chưa cầm đĩa → chỉ vào đĩa đã có món
                }
            });
            // Đĩa bẩn (Sink) và nấu (Pot/Stove) sẽ được dạy ở các level sau — không đưa vào tutorial này.
        }

        // Thớt khi đang cầm nguyên liệu; thớt đang có nguyên liệu chưa thái (để giữ E); chưa có gì thì chỉ thùng nguyên liệu.
        private static void AddChopTargets(List<Transform> into, Transform player)
        {
            if (player.GetComponentInChildren<IngredientNetworkAdapter>() != null)
            {
                AddAll<ChoppingBoardNetworkAdapter>(into);
                return;
            }

            foreach (IngredientNetworkAdapter ingredient in FindObjectsByType<IngredientNetworkAdapter>(FindObjectsSortMode.None))
            {
                if (!ingredient.IsSpawned || ingredient.IngredientState == PreparationState.Chopped) continue;
                ChoppingBoardNetworkAdapter board = ingredient.GetComponentInParent<ChoppingBoardNetworkAdapter>();
                if (board != null) into.Add(board.transform);
            }
            if (into.Count == 0) AddAll<IngredientCrateNetworkAdapter>(into);
        }

        private static void AddChoppedIngredients(List<Transform> into, Transform player)
        {
            foreach (IngredientNetworkAdapter ingredient in FindObjectsByType<IngredientNetworkAdapter>(FindObjectsSortMode.None))
                if (ingredient.IsSpawned && ingredient.IngredientState == PreparationState.Chopped && !ingredient.transform.IsChildOf(player))
                    into.Add(ingredient.transform);
        }

        // Đĩa sạch đang có trong màn (không tính đĩa người chơi đang cầm). onlyWithFood: chỉ đĩa đã có nguyên liệu.
        private static void AddPlates(List<Transform> into, bool onlyWithFood)
        {
            foreach (PlateNetworkAdapter plate in FindObjectsByType<PlateNetworkAdapter>(FindObjectsSortMode.None))
            {
                if (!plate.IsSpawned || plate.IsDirty) continue;
                if (onlyWithFood && (plate.CarryingItems == null || plate.CarryingItems.Count == 0)) continue;
                into.Add(plate.transform);
            }
        }

        private static PlayerInputNetworkAdapter FindLocalPlayer()
        {
            // Điều khiển nhiều nhân vật (level cần nhiều người, chơi thiếu người): lấy nhân vật đang điều khiển.
            PlayerInputNetworkAdapter controlled = LocalCharacterSwitcher.Controlled;
            if (controlled != null && controlled.IsSpawned) return controlled;
            foreach (PlayerInputNetworkAdapter player in FindObjectsByType<PlayerInputNetworkAdapter>(FindObjectsSortMode.None))
                if (player.IsSpawned && player.IsOwner) return player;
            return null;
        }

        // ── UI ──────────────────────────────────────────────────────────────────────

        private void BuildUI()
        {
            ScoreManager score = ScoreManager.Instance;
            _scoreAtStart = score != null ? score.CurrentScore : 0;

            var canvasGo = new GameObject("TutorialCanvas", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0; // thấp hơn Canvas_HUD / Canvas_Panel (=1) để Pause và popup luôn nằm trên tutorial
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            _panel = canvasGo;
            _canvasRect = (RectTransform)canvasGo.transform;

            var bg = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            _panelRect = (RectTransform)bg.transform;
            _panelRect.anchorMin = new Vector2(0.5f, 0f);
            _panelRect.anchorMax = new Vector2(0.5f, 0f);
            _panelRect.pivot = new Vector2(0.5f, 0f);
            _panelRect.anchoredPosition = new Vector2(0f, 60f);
            _panelRect.sizeDelta = new Vector2(1000f, 175f); // chừa chỗ cho thanh pip phía trên, tách khỏi nhãn bước
            _panelBg = bg.GetComponent<Image>();
            _panelBg.color = PanelColor;
            _panelBg.raycastTarget = false;

            BuildPips(bg.transform);
            _stepLabel = CreateText(bg.transform, "Step", 26, new Vector2(0f, 45f), CurrentYellow);
            _body = CreateText(bg.transform, "Body", 34, new Vector2(0f, -15f), Color.white);
        }

        // Thanh tiến độ: mỗi bước một ô — xám (chưa tới), vàng (đang làm), xanh (xong).
        private void BuildPips(Transform parent)
        {
            const float width = 70f, height = 8f, gap = 12f;
            float total = _steps.Count * width + (_steps.Count - 1) * gap;
            for (int i = 0; i < _steps.Count; i++)
            {
                var go = new GameObject("Pip" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(width, height);
                rect.anchoredPosition = new Vector2(-total / 2f + i * (width + gap), -12f);
                var image = go.GetComponent<Image>();
                image.color = PendingGrey;
                image.raycastTarget = false;
                _pips.Add(image);
            }
        }

        private static TMP_Text CreateText(Transform parent, string name, float size, Vector2 offset, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(30f, 0f);
            rect.offsetMax = new Vector2(-30f, 0f);
            rect.anchoredPosition = offset;
            var text = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("UI/FarmUI_Lilita SDF");
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;
            text.raycastTarget = false;
            return text;
        }
    }
}
