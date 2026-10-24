using System;
using PanicKitchen.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        private Action _onClicked;

        public void Bind(LevelSO level, bool unlocked, bool selected, Action onClicked)
        {
            bool hasLevel = level != null;
            gameObject.SetActive(true);
            _onClicked = hasLevel && unlocked ? onClicked : null;

            if (button != null)
            {
                button.onClick.RemoveListener(HandleClicked);
                button.onClick.AddListener(HandleClicked);
                button.interactable = hasLevel && unlocked;
            }

            if (thumbnail != null)
            {
                thumbnail.sprite = hasLevel ? level.thumbnail : null;
                thumbnail.enabled = hasLevel && level.thumbnail != null;
            }

            if (levelName != null)
            {
                levelName.text = hasLevel ? $"LEVEL {Mathf.Max(1, level.unlockOrder)}" : "LOCKED";
            }

            int[] scores = hasLevel
                ? new[] { level.oneStarScore, level.twoStarScore, level.threeStarScore }
                : new[] { 0, 0, 0 };
            for (int i = 0; i < starScores.Length; i++)
            {
                if (starScores[i] != null)
                {
                    starScores[i].text = hasLevel && unlocked ? scores[i].ToString() : string.Empty;
                }
            }

            if (lockedOverlay != null) lockedOverlay.SetActive(!hasLevel || !unlocked);
            if (selectedFrame != null) selectedFrame.SetActive(hasLevel && unlocked && selected);
        }

        public void Clear()
        {
            Bind(null, false, false, null);
        }

        private void HandleClicked()
        {
            _onClicked?.Invoke();
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClicked);
        }
    }
}
