using System;
using System.Collections.Generic;
using DongChiMin.Shared;
using PanicKitchen.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    /// <summary>Panel chọn level: một ScrollView dọc, mỗi chương là một <see cref="LevelChapterView"/>.</summary>
    public sealed class LevelListView : BasePanel
    {
        [Header("Navigation")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button confirmButton;

        [Header("Chapter navigation")]
        [SerializeField] private Button previousChapterButton;
        [SerializeField] private Button nextChapterButton;
        [SerializeField] private TMP_Text chapterTitle;

        [Header("Chapters")]
        [SerializeField] private LevelChapterView chapterPrefab;
        [SerializeField] private LevelCardView cardPrefab;
        [SerializeField] private Transform content;
        [SerializeField] private ScrollRect scrollRect;

        private readonly List<LevelChapterView> _sections = new List<LevelChapterView>();

        public Button CloseButton => closeButton;
        public Button ConfirmButton => confirmButton;
        public Button PreviousChapterButton => previousChapterButton;
        public Button NextChapterButton => nextChapterButton;
        public LevelCardView CardPrefab => cardPrefab;

        [Header("Detail (level đang chọn)")]
        [Tooltip("Thẻ lớn chỉ-xem của level đang chọn (LevelCard_Large).")]
        [SerializeField] private LevelCardView detailCard;
        [Tooltip("Thông tin nhanh của level (thời gian, số người, đĩa bẩn, số đơn, icon món).")]
        [SerializeField] private LevelDetailInfoView detailInfo;

        [Header("Debug")]
        [Tooltip("Nút UNLOCK ALL (DEBUG): mở mọi level + hiện level debug (Mechanic Test). Chỉ hiện ở Editor / Development Build.")]
        [SerializeField] private Button debugUnlockButton;

        public Button DebugUnlockButton => debugUnlockButton;

        protected override void Awake()
        {
            base.Awake();
            SetVisible(false);
            if (debugUnlockButton != null)
            {
                debugUnlockButton.gameObject.SetActive(Debug.isDebugBuild);
            }
        }

        public override void Show()
        {
            gameObject.SetActive(true);
            SetVisible(true);
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
            base.Show();
        }

        public override void Hide(Action onComplete = null)
        {
            base.Hide(() =>
            {
                SetVisible(false);
                onComplete?.Invoke();
            });
        }

        private void SetVisible(bool visible)
        {
            CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) return;
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }

        /// <summary>Đảm bảo đủ <paramref name="count"/> section chương (tạo thêm từ prefab nếu thiếu).</summary>
        public IReadOnlyList<LevelChapterView> EnsureSections(int count)
        {
            _sections.RemoveAll(section => section == null);
            while (_sections.Count < count && chapterPrefab != null && content != null)
                _sections.Add(Instantiate(chapterPrefab, content));
            return _sections;
        }

        /// <summary>Chỉ hiện chương <paramref name="index"/>, cập nhật tiêu đề và nút chuyển chương.</summary>
        public void ShowChapter(int index, int count, string title)
        {
            for (int i = 0; i < _sections.Count; i++)
                _sections[i].gameObject.SetActive(i == index);
            if (chapterTitle != null) chapterTitle.text = title;
            // Chương đầu/cuối: giữ nút ở nguyên chỗ nhưng tắt tương tác (làm mờ) để tiêu đề luôn cân giữa hai mũi tên.
            if (previousChapterButton != null)
            {
                previousChapterButton.gameObject.SetActive(true);
                previousChapterButton.interactable = index > 0;
            }
            if (nextChapterButton != null)
            {
                nextChapterButton.gameObject.SetActive(true);
                nextChapterButton.interactable = index + 1 < count;
            }
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
        }

        public void SetSelectedLevel(LevelSO level)
        {
            if (confirmButton != null) confirmButton.interactable = level != null;
        }

        /// <summary>Khung chi tiết bên phải: thẻ lớn của level đang chọn + bảng mốc sao theo số người.</summary>
        public void SetDetail(LevelSO level, int earnedStars, int playerCount)
        {
            if (detailCard != null)
            {
                if (level == null) detailCard.ShowEmpty("SELECT A LEVEL");
                else detailCard.BindPreview(level, earnedStars, playerCount);
            }

            if (detailInfo != null) detailInfo.Bind(level);
        }
    }
}
