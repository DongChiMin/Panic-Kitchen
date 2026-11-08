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
    /// Level không phải tutorial → component tự tắt.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        private const float PollInterval = 0.25f;
        private const float StepHoldSeconds = 1.2f;

        [Tooltip("Level dùng khi không có session (debug flow).")]
        [SerializeField] private LevelSO _fallbackLevel;

        private sealed class Step
        {
            public string Text;
            public Func<bool> IsDone;
        }

        private readonly List<Step> _steps = new List<Step>();
        private int _index;
        private float _pollTimer;
        private float _holdTimer = -1f;
        private float _finishTimer = -1f;

        private int _scoreAtStart;
        private bool _sawDirtyPlate;
        private Vector3 _playerStartPosition;
        private bool _hasPlayerStart;

        private GameObject _panel;
        private TMP_Text _stepLabel;
        private TMP_Text _body;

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
                _holdTimer = StepHoldSeconds;
                _body.text = "<color=#7CFF7C>" + _steps[_index].Text + "</color>"; // font Lilita không có glyph ✔
            }
        }

        private void Advance()
        {
            _holdTimer = -1f;
            _index++;
            if (_index >= _steps.Count)
            {
                _stepLabel.text = "TUTORIAL COMPLETE";
                _body.text = "Nice work! Finish the remaining orders before time runs out.";
                _finishTimer = 6f;
                return;
            }
            ShowStep();
        }

        private void ShowStep()
        {
            _stepLabel.text = $"TUTORIAL  {_index + 1}/{_steps.Count}";
            _body.text = _steps[_index].Text;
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
                }
            });

            _steps.Add(new Step
            {
                Text = "Put it on a <b>Chopping Board</b> with <b>Space</b>, then hold <b>E</b> to chop it.",
                IsDone = () =>
                {
                    foreach (IngredientNetworkAdapter ingredient in FindObjectsByType<IngredientNetworkAdapter>(FindObjectsSortMode.None))
                        if (ingredient.IsSpawned && ingredient.IngredientState == PreparationState.Chopped) return true;
                    return false;
                }
            });

            _steps.Add(new Step
            {
                Text = "Pick up a <b>Plate</b> and add the chopped ingredients. Match the order on the top of the screen!",
                IsDone = () =>
                {
                    foreach (PlateNetworkAdapter plate in FindObjectsByType<PlateNetworkAdapter>(FindObjectsSortMode.None))
                        if (plate.IsSpawned && plate.CarryingItems != null && plate.CarryingItems.Count >= 2) return true;
                    return false;
                }
            });

            _steps.Add(new Step
            {
                Text = "Carry the plate to the <b>Delivery Counter</b> and drop it with <b>Space</b>.",
                IsDone = () =>
                {
                    ScoreManager score = ScoreManager.Instance;
                    return score != null && score.CurrentScore > _scoreAtStart;
                }
            });

            _steps.Add(new Step
            {
                Text = "Dirty plates come back! Put one in the <b>Sink</b> and hold <b>E</b> to wash it.",
                IsDone = () =>
                {
                    int dirty = 0;
                    foreach (PlateNetworkAdapter plate in FindObjectsByType<PlateNetworkAdapter>(FindObjectsSortMode.None))
                        if (plate.IsSpawned && plate.IsDirty) dirty++;
                    if (dirty > 0) _sawDirtyPlate = true;
                    return _sawDirtyPlate && dirty == 0;
                }
            });

            _steps.Add(new Step
            {
                Text = "Meat must be cooked: chop it, drop it in the <b>Pot</b>, and put the pot on the <b>Stove</b>.",
                IsDone = () =>
                {
                    foreach (PotNetworkAdapter pot in FindObjectsByType<PotNetworkAdapter>(FindObjectsSortMode.None))
                        if (pot.IsSpawned && pot.IsCarrying && pot.IsAllIngredientsCooked) return true;
                    return false;
                }
            });
        }

        private static PlayerInputNetworkAdapter FindLocalPlayer()
        {
            foreach (PlayerInputNetworkAdapter player in FindObjectsByType<PlayerInputNetworkAdapter>(FindObjectsSortMode.None))
                if (player.IsSpawned && player.IsOwner) return player;
            return null;
        }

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

            var bg = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            var bgRect = (RectTransform)bg.transform;
            bgRect.anchorMin = new Vector2(0.5f, 0f);
            bgRect.anchorMax = new Vector2(0.5f, 0f);
            bgRect.pivot = new Vector2(0.5f, 0f);
            bgRect.anchoredPosition = new Vector2(0f, 60f);
            bgRect.sizeDelta = new Vector2(1000f, 150f);
            bg.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.82f);

            _stepLabel = CreateText(bg.transform, "Step", 26, new Vector2(0f, 45f), new Color(1f, 0.82f, 0.25f));
            _body = CreateText(bg.transform, "Body", 34, new Vector2(0f, -15f), Color.white);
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
            return text;
        }
    }
}
