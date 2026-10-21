using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DongChiMin.Shared;

namespace PanicKitchen.Menu.Presentation
{
    public class CharacterSelectView : BasePanel
    {
        [Header("UI Controls")]
        [SerializeField] private Button _prevBtn;
        [SerializeField] private Button _nextBtn;
        [SerializeField] private Button _confirmBtn;
        [SerializeField] private Button _closeBtn;

        [Header("UI Displays")]
        [SerializeField] private TextMeshProUGUI _characterNameText;
        [SerializeField] private Image _characterIcon;

        public Button PrevBtn => _prevBtn;
        public Button NextBtn => _nextBtn;
        public Button ConfirmBtn => _confirmBtn;
        public Button CloseBtn => _closeBtn;
        public TextMeshProUGUI CharacterNameText => _characterNameText;
        public Image CharacterIcon => _characterIcon;

        public void SetCharacterInfo(string characterName, Sprite icon = null)
        {
            if (_characterNameText != null)
            {
                _characterNameText.text = characterName;
            }

            if (_characterIcon != null)
            {
                if (icon != null)
                {
                    _characterIcon.sprite = icon;
                    _characterIcon.gameObject.SetActive(true);
                }
                else
                {
                    _characterIcon.gameObject.SetActive(false);
                }
            }
        }

        public override void Show()
        {
            gameObject.SetActive(true);
            var cg = GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
            try
            {
                base.Show();
            }
            catch
            {
                // Fallback nếu thiếu UIPanelEvent hoặc contentEffect
            }
        }

        public override void Hide(System.Action onComplete = null)
        {
            var cg = GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
            }
            try
            {
                base.Hide(() =>
                {
                    gameObject.SetActive(false);
                    onComplete?.Invoke();
                });
            }
            catch
            {
                gameObject.SetActive(false);
                onComplete?.Invoke();
            }
        }
    }
}
