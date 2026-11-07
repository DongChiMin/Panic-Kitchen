using System;
using System.Collections.Generic;
using DongChiMin.Shared;
using PanicKitchen.Item;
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

        [Header("Chapters")]
        [SerializeField] private LevelChapterView chapterPrefab;
        [SerializeField] private LevelCardView cardPrefab;
        [SerializeField] private Transform content;
        [SerializeField] private ScrollRect scrollRect;

        private readonly List<LevelChapterView> _sections = new List<LevelChapterView>();

        public Button CloseButton => closeButton;
        public Button ConfirmButton => confirmButton;
        public LevelCardView CardPrefab => cardPrefab;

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
            for (int i = 0; i < _sections.Count; i++)
                _sections[i].gameObject.SetActive(i < count);
            return _sections;
        }

        public void SetSelectedLevel(LevelSO level)
        {
            if (confirmButton != null) confirmButton.interactable = level != null;
        }
    }
}
