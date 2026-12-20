using System;
using System.Collections.Generic;
using DongChiMin.Shared;
using PanicKitchen.Core;
using PanicKitchen.Gameplay.UI;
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
        private const float WrongFlashSeconds = 3.5f;
        private const float CompleteShowSeconds = 4f;
        /// <summary>Từ bước này (ghép đĩa) trở đi, đơn khớp món trên đĩa được viền sáng.</summary>
        private const int OrderHighlightFromStep = 4;
        /// <summary>Qua bước này (đã chặt xong) thì nút góc phải thành FINISH: thoát thẳng, không hỏi.</summary>
        private const int FinishUnlockedAtStep = 4;
        private const string TomatoId = "tomato";
        private const string TomatoDishId = "salad_t";
        /// <summary>Số đơn giao đúng để hoàn thành tutorial.</summary>
        private const int OrdersAfterDeliverStep = 1;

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
            /// <summary>Chạy một lần khi bước bắt đầu (vd mở khóa đơn hàng, cho đồng hồ chạy).</summary>
            public Action OnEnter;
            /// <summary>Chỉ những vật thể mà hàm này trả true mới highlight / nhận phím trong bước này. Null = không chặn gì.</summary>
            public Func<GameObject, bool> Allow;
            /// <summary>Khóa phím cầm/thả (Space): bước chỉ cho tương tác bằng E (vd chặt).</summary>
            public bool BlockPickDrop;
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

        private float _wrongFlashTimer = -1f;
        private OrderManager _subscribedOrders;
        private Vector3 _playerStartPosition;
        private bool _hasPlayerStart;

        private GameObject _panel;
        private RectTransform _panelRect;
        private RectTransform _canvasRect;
        private Image _panelBg;
        private TMP_Text _stepLabel;
        private TMP_Text _body;
        private Camera _camera;
        private bool _solo;
        private bool _finished;
        private TMP_Text _exitLabel;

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

            _solo = GameplaySessionData.IsSolo;

            // Học xong mới có áp lực: chưa ra đơn, đơn không hết hạn, đồng hồ đứng, tới khi tới bước tương ứng.
            OrderManager.TutorialHoldSpawning = true;
            OrderManager.TutorialHoldExpiry = true;
            LevelTimerUIController.SetTutorialHold(true);

            // Đơn đầu tiên luôn là salad cà chua (khớp bước hướng dẫn lấy cà chua).
            if (level.availableRecipes != null)
                OrderManager.TutorialNextOrder = level.availableRecipes.Find(d => d != null && d.DishID == TomatoDishId);

            BuildSteps();
            BuildUI();
            ShowStep();
        }

        // Giao sai món: nhắc ngay thay vì để người chơi đoán.
        private void SubscribeWrongDelivery()
        {
            if (_subscribedOrders != null || OrderManager.Instance == null) return;
            _subscribedOrders = OrderManager.Instance;
            _subscribedOrders.OnWrongOrderDelivered += HandleWrongDelivery;
        }

        private void HandleWrongDelivery() => _wrongFlashTimer = WrongFlashSeconds;

        // ── Skip / Finish (chỉ khi chơi tutorial một mình từ popup đầu game) ─────────

        private void OnExitClicked()
        {
            if (ExitUnlocked) GameSessionExit.Leave();
            else ConfirmData.Ask("SKIP TUTORIAL", "Go back to the menu?", GameSessionExit.Leave, "SKIP");
        }

        // Đã học đủ cơ bản (chặt xong) hoặc hết tutorial: thoát thẳng, không cần hỏi lại.
        private bool ExitUnlocked => _finished || _index >= FinishUnlockedAtStep;

        // HUD hướng dẫn tắt: đồng hồ level bắt đầu đếm ngược và đơn bắt đầu hết hạn như level bình thường.
        private void StartRealRound()
        {
            OrderManager.TutorialHoldExpiry = false;
            LevelTimerUIController.SetTutorialHold(false);
        }

        // ── Viền sáng quanh đơn hàng khớp món đang có trên đĩa ───────────────────────

        private OrderItem _framedItem;
        private RectTransform _frame;
        private Image[] _frameBars;
        private float _orderPollTimer;

        private static DishSO FindPlateDish()
        {
            foreach (PlateNetworkAdapter plate in FindObjectsByType<PlateNetworkAdapter>(FindObjectsSortMode.None))
            {
                if (!plate.IsSpawned || plate.CarryingItems == null || plate.CarryingItems.Count == 0) continue;
                if (plate.MatchingRecipe != null && plate.MatchingRecipe.IsContainAll(plate.CarryingItems)) return plate.MatchingRecipe;
            }
            return null;
        }

        private void UpdateOrderHighlight()
        {
            bool active = _index >= OrderHighlightFromStep && _index < _steps.Count;

            _orderPollTimer -= Time.unscaledDeltaTime;
            if (_orderPollTimer <= 0f)
            {
                _orderPollTimer = PollInterval;
                OrderItem target = null;
                DishSO dish = active ? FindPlateDish() : null;
                if (dish != null)
                {
                    foreach (OrderItem item in FindObjectsByType<OrderItem>(FindObjectsSortMode.None))
                        if (item.IsMatchingDish(dish)) { target = item; break; }
                }
                if (target != _framedItem) SetFramedItem(target);
            }

            if (_frame != null)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f);
                foreach (Image bar in _frameBars) bar.color = new Color(1f, 0.85f, 0.2f, pulse);
            }
        }

        private void SetFramedItem(OrderItem item)
        {
            if (_frame != null) Destroy(_frame.gameObject);
            _frame = null;
            _frameBars = null;
            _framedItem = item;
            if (item == null) return;

            // Gắn khung làm con của thẻ đơn: vẽ cùng canvas HUD (canvas tutorial nằm dưới HUD) và đi theo thẻ khi nó di chuyển.
            var root = new GameObject("TutorialOrderFrame", typeof(RectTransform), typeof(LayoutElement));
            root.GetComponent<LayoutElement>().ignoreLayout = true;
            root.transform.SetParent(item.transform, false);
            _frame = (RectTransform)root.transform;
            _frame.anchorMin = Vector2.zero;
            _frame.anchorMax = Vector2.one;
            _frame.offsetMin = new Vector2(-8f, -8f);
            _frame.offsetMax = new Vector2(8f, 8f);

            const float t = 6f;
            _frameBars = new[]
            {
                CreateBar(_frame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -t), Vector2.zero),   // trên
                CreateBar(_frame, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, t)),     // dưới
                CreateBar(_frame, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(t, 0f)),     // trái
                CreateBar(_frame, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-t, 0f), Vector2.zero),    // phải
            };
        }

        private static Image CreateBar(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private void RefreshExitLabel()
        {
            if (_exitLabel != null) _exitLabel.text = ExitUnlocked ? "FINISH" : "SKIP";
        }

        // Nội dung thân panel: chữ của bước; giao sai thì báo đỏ vài giây.
        private void UpdateBody()
        {
            if (_index >= _steps.Count) return;
            Step step = _steps[_index];

            string text;
            if (_wrongFlashTimer > 0f)
            {
                _wrongFlashTimer -= Time.unscaledDeltaTime;
                text = "<color=#FF7A7A>Wrong plate. Check the order at the top!</color>";
            }
            else
            {
                text = step.Text;
            }
            if (_body.text != text) _body.text = text;
        }

        private void OnDestroy()
        {
            if (_panel != null) Destroy(_panel);
            if (_frame != null) Destroy(_frame.gameObject);
            if (_subscribedOrders != null) _subscribedOrders.OnWrongOrderDelivered -= HandleWrongDelivery;
            // Trả lại trạng thái bình thường cho các level khác.
            OrderManager.TutorialHoldSpawning = false;
            OrderManager.TutorialHoldExpiry = false;
            OrderManager.TutorialNextOrder = null;
            LevelTimerUIController.SetTutorialHold(false);
            PlayerInputNetworkAdapter.SetInteractionFilter(null);
        }

        private void Update()
        {
            AnimatePanel();
            UpdateMarkers();
            UpdateOrderHighlight();

            if (_finishTimer >= 0f)
            {
                _finishTimer -= Time.unscaledDeltaTime;
                if (_finishTimer < 0f)
                {
                    _panel.SetActive(false);
                    StartRealRound();
                }
                return;
            }

            if (_holdTimer >= 0f)
            {
                _holdTimer -= Time.unscaledDeltaTime;
                if (_holdTimer < 0f) Advance();
                return;
            }

            SubscribeWrongDelivery();
            if (_index < _steps.Count)
            {
                UpdateBody();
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
                PlayerInputNetworkAdapter.SetInteractionFilter(null); // tutorial xong: chạm được mọi thứ
                if (_solo)
                {
                    _body.text = "Great job! The timer starts now. Keep serving orders!";
                    _finishTimer = CompleteShowSeconds; // giữ panel vài giây rồi tắt HUD hướng dẫn và cho đồng hồ chạy
                    _finished = true;
                    RefreshExitLabel();
                    return;
                }
                _body.text = "Great job! The timer starts now. Keep serving orders!";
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
            _wrongFlashTimer = -1f;
            RefreshExitLabel();
            PlayerInputNetworkAdapter.SetInteractionFilter(_steps[_index].Allow, _steps[_index].BlockPickDrop);
            _steps[_index].OnEnter?.Invoke();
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

        private static int DeliveredOrders => OrderManager.Instance != null ? OrderManager.Instance.CompletedOrderCount : 0;

        private static Func<GameObject, bool> Only<T>() where T : Component => go => go.GetComponentInParent<T>() != null;

        // Đồ nằm trên quầy/thớt được tương tác qua chính quầy đó (carrier), nên quầy đang giữ thứ hợp lệ cũng phải được phép.
        private static Func<GameObject, bool> OrHolding(Func<GameObject, bool> direct) => go =>
        {
            if (direct(go)) return true;
            ICarrier carrier = go.GetComponentInParent<ICarrier>();
            IHoldable item = carrier != null ? carrier.CarryingItem : null;
            return item != null && direct(item.GetTransform().gameObject);
        };

        // Thớt đang đặt nguyên liệu (thớt trống không được highlight).
        private static bool IsLoadedBoard(GameObject go)
        {
            ChoppingBoardNetworkAdapter board = go.GetComponentInParent<ChoppingBoardNetworkAdapter>();
            return board != null && board.GetComponentInChildren<IngredientNetworkAdapter>() != null;
        }

        private static bool IsTomatoCrate(IngredientCrateNetworkAdapter crate) =>
            crate != null && crate.IngredientData != null && crate.IngredientData.IngredientId == TomatoId;

        private void BuildSteps()
        {
            // Mỗi bước chỉ cho chạm vào đúng thứ đang được hướng dẫn (Allow); các thứ khác không highlight và không nhận phím.

            // 1 — Di chuyển. Chưa có đơn, chưa có đồng hồ, chưa chạm được gì.
            _steps.Add(new Step
            {
                Text = "Move with <b>W A S D</b>.",
                Allow = _ => false,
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

            // 2 — Lấy cà chua (đơn đầu tiên luôn là cà chua).
            _steps.Add(new Step
            {
                Text = "Grab a <b>tomato</b> from its crate. Press <b>Space</b>.",
                Allow = go => IsTomatoCrate(go.GetComponentInParent<IngredientCrateNetworkAdapter>()),
                IsDone = () =>
                {
                    foreach (IngredientNetworkAdapter ingredient in FindObjectsByType<IngredientNetworkAdapter>(FindObjectsSortMode.None))
                        if (ingredient.IsSpawned && ingredient.IsPickedUp) return true;
                    return false;
                },
                FillTargets = (into, _) =>
                {
                    foreach (IngredientCrateNetworkAdapter crate in FindObjectsByType<IngredientCrateNetworkAdapter>(FindObjectsSortMode.None))
                        if (IsTomatoCrate(crate)) into.Add(crate.transform);
                }
            });

            // 3 — Đặt lên thớt.
            _steps.Add(new Step
            {
                Text = "Put it on the <b>chopping board</b>. Press <b>Space</b>.",
                Allow = Only<ChoppingBoardNetworkAdapter>(),
                IsDone = () =>
                {
                    foreach (IngredientNetworkAdapter ingredient in FindObjectsByType<IngredientNetworkAdapter>(FindObjectsSortMode.None))
                        if (ingredient.IsSpawned && ingredient.GetComponentInParent<ChoppingBoardNetworkAdapter>() != null) return true;
                    return false;
                },
                FillTargets = (into, _) => AddAll<ChoppingBoardNetworkAdapter>(into)
            });

            // 4 — Chặt (giữ E).
            _steps.Add(new Step
            {
                Text = "Hold <b>E</b> to chop it.",
                Allow = IsLoadedBoard,   // chỉ thớt đang có nguyên liệu mới highlight
                BlockPickDrop = true,    // chỉ cho chặt (E), không cho nhấc nguyên liệu đi
                IsDone = () =>
                {
                    foreach (IngredientNetworkAdapter ingredient in FindObjectsByType<IngredientNetworkAdapter>(FindObjectsSortMode.None))
                        if (ingredient.IsSpawned && ingredient.IngredientState == PreparationState.Chopped) return true;
                    return false;
                },
                FillTargets = (into, _) =>
                {
                    foreach (ChoppingBoardNetworkAdapter board in FindObjectsByType<ChoppingBoardNetworkAdapter>(FindObjectsSortMode.None))
                        if (IsLoadedBoard(board.gameObject)) into.Add(board.transform);
                }
            });

            // 5 — Ghép đĩa. Từ đây mới ra đơn đầu tiên (đồng hồ vẫn đứng, đơn chưa hết hạn).
            _steps.Add(new Step
            {
                Text = "Grab a <b>plate</b> and add the tomato. Match the order!",
                Allow = OrHolding(go => go.GetComponentInParent<PlateNetworkAdapter>() != null
                                        || go.GetComponentInParent<PlateStationNetworkAdapter>() != null
                                        || go.GetComponentInParent<ChoppingBoardNetworkAdapter>() != null
                                        || go.GetComponentInParent<IngredientNetworkAdapter>() != null),
                OnEnter = () => OrderManager.TutorialHoldSpawning = false,
                IsDone = () =>
                {
                    // Xong khi có đĩa chứa ĐÚNG và ĐỦ một món của level.
                    foreach (PlateNetworkAdapter plate in FindObjectsByType<PlateNetworkAdapter>(FindObjectsSortMode.None))
                        if (plate.IsSpawned && plate.CarryingItems != null && plate.CarryingItems.Count > 0
                            && plate.MatchingRecipe != null && plate.MatchingRecipe.IsContainAll(plate.CarryingItems)) return true;
                    return false;
                },
                FillTargets = (into, player) =>
                {
                    // Chưa cầm đĩa: chỉ vào bệ đĩa (đĩa xếp sẵn trong đó), không chỉ vào từng đĩa.
                    if (player.GetComponentInChildren<PlateNetworkAdapter>() == null) { AddAll<PlateStationNetworkAdapter>(into); return; }
                    AddChoppedIngredients(into, player);
                    if (into.Count == 0) AddAll<ChoppingBoardNetworkAdapter>(into);
                }
            });

            // 6 — Giao đĩa. Giao xong đơn đầu tiên thì mới bắt đầu có áp lực (bước sau).
            _steps.Add(new Step
            {
                Text = "Take the plate to the <b>delivery counter</b>. Press <b>Space</b>.",
                Allow = OrHolding(go => go.GetComponentInParent<DeliveryCounterNetworkAdapter>() != null
                                        || go.GetComponentInParent<PlateNetworkAdapter>() != null
                                        || go.GetComponentInParent<PlateStationNetworkAdapter>() != null
                                        || go.GetComponentInParent<ChoppingBoardNetworkAdapter>() != null),
                IsDone = () => DeliveredOrders >= OrdersAfterDeliverStep,
                FillTargets = (into, player) =>
                {
                    if (player.GetComponentInChildren<PlateNetworkAdapter>() != null) AddAll<DeliveryCounterNetworkAdapter>(into);
                    else AddPlates(into, true); // chưa cầm đĩa → chỉ vào đĩa đã có món
                }
            });

            // Giao đúng một đơn là xong tutorial (không có vòng cuối). Đĩa bẩn (Sink) và nấu (Pot/Stove) sẽ được dạy ở các level sau — layout tutorial chưa có sink, không đưa vào.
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
            var canvasGo = new GameObject("TutorialCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
            _panelRect.sizeDelta = new Vector2(1000f, 215f); // chừa chỗ cho thanh pip phía trên và dòng gợi ý phía dưới
            _panelBg = bg.GetComponent<Image>();
            _panelBg.color = PanelColor;
            _panelBg.raycastTarget = false;

            BuildPips(bg.transform);
            _stepLabel = CreateText(bg.transform, "Step", 26, new Vector2(0f, 45f), CurrentYellow);
            _body = CreateText(bg.transform, "Body", 34, new Vector2(0f, -15f), Color.white);
            if (_solo) BuildExitButton(bg.transform);
        }

        // Nút góc trên-phải của panel. Chữ SKIP trong lúc học, đổi thành FINISH khi xong hết các bước.
        private void BuildExitButton(Transform parent)
        {
            var go = new GameObject("ExitButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(150f, 46f);
            rect.anchoredPosition = new Vector2(-14f, -14f);

            var image = go.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.18f);
            go.GetComponent<Button>().onClick.AddListener(OnExitClicked);

            _exitLabel = CreateText(go.transform, "Label", 26, Vector2.zero, Color.white);
            _exitLabel.text = "SKIP";
            _exitLabel.raycastTarget = false;
            var labelRect = (RectTransform)_exitLabel.transform;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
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
