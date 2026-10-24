using System;
using DongChiMin.Shared;
using PanicKitchen.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public sealed class LevelListView : BasePanel
    {
        [Header("Navigation")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button previousChapterButton;
        [SerializeField] private Button nextChapterButton;
        [SerializeField] private Button confirmButton;

        [Header("Chapter")]
        [SerializeField] private TMP_Text chapterTitle;
        [SerializeField] private TMP_Text pageIndicator;
        [SerializeField] private LevelCardView[] levelCards = new LevelCardView[8];

        [Header("Selected level details")]
        [SerializeField] private TMP_Text selectedLevelName;
        [SerializeField] private Image selectedThumbnail;
        [SerializeField] private TMP_Text selectedDuration;
        [SerializeField] private TMP_Text[] selectedStarScores = new TMP_Text[3];

        public Button CloseButton => closeButton;
        public Button PreviousChapterButton => previousChapterButton;
        public Button NextChapterButton => nextChapterButton;
        public Button ConfirmButton => confirmButton;
        public LevelCardView[] LevelCards => levelCards;

        protected override void Awake()
        {
            base.Awake();
            ResolveReferences();
            SetVisible(false);
        }

        private void ResolveReferences()
        {
            if (levelCards == null || levelCards.Length == 0 || Array.TrueForAll(levelCards, card => card == null))
                levelCards = GetComponentsInChildren<LevelCardView>(true);
        }

        public override void Show()
        {
            ResolveReferences();
            gameObject.SetActive(true);
            SetVisible(true);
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

        public void SetChapter(string title, int currentChapter, int chapterCount)
        {
            if (chapterTitle != null) chapterTitle.text = title;
            if (pageIndicator != null) pageIndicator.text = $"{currentChapter + 1}/{Mathf.Max(1, chapterCount)}";
            if (previousChapterButton != null) previousChapterButton.interactable = currentChapter > 0;
            if (nextChapterButton != null) nextChapterButton.interactable = currentChapter + 1 < chapterCount;
        }

        public void SetSelectedLevel(LevelSO level)
        {
            if (selectedLevelName != null)
                selectedLevelName.text = level != null && !string.IsNullOrWhiteSpace(level.levelName)
                    ? level.levelName.ToUpperInvariant()
                    : level != null ? $"LEVEL {Mathf.Max(1, level.unlockOrder)}" : "SELECT LEVEL";
            if (selectedThumbnail != null)
            {
                selectedThumbnail.sprite = level != null ? level.thumbnail : null;
                selectedThumbnail.enabled = level != null && level.thumbnail != null;
            }
            if (selectedDuration != null)
            {
                int seconds = level != null ? Mathf.RoundToInt(level.levelDuration) : 0;
                selectedDuration.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }

            int[] scores = level != null
                ? new[] { level.oneStarScore, level.twoStarScore, level.threeStarScore }
                : new[] { 0, 0, 0 };
            for (int i = 0; i < selectedStarScores.Length; i++)
            {
                if (selectedStarScores[i] != null)
                    selectedStarScores[i].text = level != null ? scores[i].ToString() : "-";
            }

            if (confirmButton != null) confirmButton.interactable = level != null;
        }
    }
}
