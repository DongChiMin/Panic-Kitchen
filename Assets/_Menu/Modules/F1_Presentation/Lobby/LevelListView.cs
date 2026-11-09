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

#if UNITY_EDITOR
        private Button _editorUnlockButton;

        public Button GetEditorUnlockButton()
        {
            if (_editorUnlockButton != null) return _editorUnlockButton;
            if (confirmButton == null) return null;

            _editorUnlockButton = Instantiate(confirmButton, confirmButton.transform.parent);
            _editorUnlockButton.name = "Btn_UnlockAllEditor";
            RectTransform rect = (RectTransform)_editorUnlockButton.transform;
            rect.sizeDelta = new Vector2(240f, 56f);
            rect.anchoredPosition = new Vector2(-300f, -360f);
            TMP_Text label = _editorUnlockButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = "UNLOCK ALL";
                label.enableAutoSizing = false;
                label.fontSize = 24f;
            }
            return _editorUnlockButton;
        }
#endif

        protected override void Awake()
        {
            base.Awake();
            SetVisible(false);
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
            // Chương đầu/cuối: ẩn hẳn nút tương ứng.
            if (previousChapterButton != null) previousChapterButton.gameObject.SetActive(index > 0);
            if (nextChapterButton != null) nextChapterButton.gameObject.SetActive(index + 1 < count);
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
        }

        public void SetSelectedLevel(LevelSO level)
        {
            if (confirmButton != null) confirmButton.interactable = level != null;
        }
    }
}
