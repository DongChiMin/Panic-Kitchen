using System;
using PanicKitchen.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace PanicKitchen.Menu.Presentation
{
    public sealed class LevelCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image thumbnail;
        [SerializeField] private TMP_Text levelName;
        [SerializeField] private TMP_Text[] starScores = new TMP_Text[3];
        [SerializeField] private GameObject lockedOverlay;
        [SerializeField] private GameObject selectedFrame;
        [Tooltip("Nhãn \"2 PLAYERS\" cho level cần nhiều người (LevelSO.requiredPlayers > 1).")]
        [SerializeField] private GameObject playersBadge;
        [SerializeField] private TMP_Text playersBadgeLabel;

        private Action _onClicked;

        private void Awake()
        {
            ResolveReferences();
        }

        private void ResolveReferences()
        {
            Image[] images = GetComponentsInChildren<Image>(true);
            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
            var scoreLabels = new List<TMP_Text>(3);

            foreach (Image image in images)
            {
                if (thumbnail == null && (image.name == "Thumbnail" || image.name == "BG_Level")) thumbnail = image;
                else if (selectedFrame == null && image.name == "SelectedFrame") selectedFrame = image.gameObject;
                else if (lockedOverlay == null && image.name == "LockedOverlay") lockedOverlay = image.gameObject;
            }

            foreach (TMP_Text text in texts)
            {
                if (levelName == null && text.name == "Label_Lv") levelName = text;
                if (text.name == "PonitRequire") scoreLabels.Add(text);
            }

            if ((starScores == null || starScores.Length == 0) && scoreLabels.Count > 0)
                starScores = scoreLabels.ToArray();

            // Keep the click target on the card root. The prefab's legacy Button is
            // nested under BG, so foreground images/text can intercept its raycast.
            Button rootButton = GetComponent<Button>();
            if (rootButton == null) rootButton = gameObject.AddComponent<Button>();
            button = rootButton;
            if (button.targetGraphic == null) button.targetGraphic = thumbnail;

        }

        // earnedStars lấy từ LevelProgressData (sao tốt nhất của người chơi); chưa chơi => 0 => sao xám.
        // playerCount: số người chơi trong phòng → điểm mốc sao trên thẻ đã nhân theo số người (LevelSO.GetStarThresholds).
        public void Bind(LevelSO level, bool unlocked, bool selected, Action onClicked, int earnedStars = 0, int playerCount = 1)
        {
            ResolveReferences();
            bool hasLevel = level != null;
            gameObject.SetActive(true);
            _onClicked = hasLevel && unlocked ? onClicked : null;

            foreach (Button cardButton in GetComponentsInChildren<Button>(true))
            {
                cardButton.enabled = true;
                bool clickable = hasLevel && unlocked;
                // Thẻ khóa giữ nguyên màu (chỉ phần ảnh được thay bằng mảng màu + ổ khóa), không để ColorTint làm mờ cả thẻ.
                cardButton.transition = clickable ? Selectable.Transition.ColorTint : Selectable.Transition.None;
                cardButton.onClick.RemoveListener(HandleClicked);
                cardButton.onClick.AddListener(HandleClicked);
                cardButton.interactable = clickable;
                if (!clickable && cardButton.targetGraphic != null)
                    cardButton.targetGraphic.CrossFadeColor(Color.white, 0f, true, true);
            }

            if (thumbnail != null)
            {
                thumbnail.sprite = hasLevel ? level.thumbnail : null;
                thumbnail.enabled = hasLevel && level.thumbnail != null;
            }

            if (levelName != null)
            {
                levelName.text = hasLevel && !string.IsNullOrWhiteSpace(level.levelName)
                    ? level.levelName.ToUpperInvariant()
                    : hasLevel ? $"LEVEL {Mathf.Max(1, level.unlockOrder)}" : "LOCKED";
            }

            int[] scores = hasLevel
                ? level.GetStarThresholds(playerCount)
                : new[] { 0, 0, 0 };
            for (int i = 0; i < starScores.Length; i++)
            {
                if (starScores[i] != null)
                {
                    starScores[i].text = hasLevel && unlocked ? scores[i].ToString() : string.Empty;
                    Transform fill = starScores[i].transform.parent.Find("StarClear");
                    // Chưa đạt: ẩn phần sao vàng, chỉ còn bóng sao tối (StarOutline) như ô trống.
                    if (fill != null) fill.gameObject.SetActive(i < earnedStars);
                }
            }

            // Chưa mở khoá cũng hiện lớp "LOCKED" rõ ràng (trước đây chỉ làm mờ thẻ nên trông như lỗi hiển thị).
            if (lockedOverlay != null) lockedOverlay.SetActive(!hasLevel || level.levelPrefab == null || !unlocked);

            int requiredPlayers = hasLevel ? level.requiredPlayers : 1;
            if (playersBadge != null) playersBadge.SetActive(requiredPlayers > 1);
            if (playersBadgeLabel != null && requiredPlayers > 1) playersBadgeLabel.text = $"{requiredPlayers} PLAYERS";
            if (selectedFrame != null)
            {
                bool showSelected = hasLevel && unlocked && selected;
                selectedFrame.SetActive(showSelected);
                // Viền cam nằm SAU thẻ (nhô ra quanh mép) — không phủ lên chữ/sao như trước.
                if (showSelected) selectedFrame.transform.SetAsFirstSibling();
            }

            if (button != null && button.targetGraphic != null)
                button.targetGraphic.color = Color.white;
        }

        public void Clear()
        {
            Bind(null, false, false, null);
        }

        /// <summary>Thẻ trống kèm dòng chữ (vd "NO LEVEL SELECTED"): không thumbnail, không điểm sao, không icon khóa.</summary>
        public void ShowEmpty(string label)
        {
            Bind(null, false, false, null);
            if (levelName != null) levelName.text = label;
            if (lockedOverlay != null) lockedOverlay.SetActive(false);
        }

        public void BindPreview(LevelSO level, int earnedStars = 0, int playerCount = 1)
        {
            Bind(level, true, false, null, earnedStars, playerCount);
            _onClicked = null;
            foreach (Button cardButton in GetComponentsInChildren<Button>(true))
            {
                // Preview cards are intentionally read-only, but should retain their full color.
                cardButton.transition = Selectable.Transition.None;
                cardButton.interactable = false;
                if (cardButton.targetGraphic != null)
                {
                    cardButton.targetGraphic.color = Color.white;
                    // Tắt interactable khi còn ColorTint sẽ fade CanvasRenderer sang màu disabled (mờ);
                    // đổi transition sang None không xoá màu đó nên phải đặt lại.
                    cardButton.targetGraphic.CrossFadeColor(Color.white, 0f, true, true);
                }
            }
            if (selectedFrame != null) selectedFrame.SetActive(false);
        }

        private void HandleClicked()
        {
            _onClicked?.Invoke();
        }

        private void OnDestroy()
        {
            foreach (Button cardButton in GetComponentsInChildren<Button>(true))
                cardButton.onClick.RemoveListener(HandleClicked);
        }
    }
}
