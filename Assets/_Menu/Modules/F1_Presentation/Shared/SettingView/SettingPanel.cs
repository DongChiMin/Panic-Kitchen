using DongChiMin.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class SettingPanel : BasePanel
    {
        [System.Serializable]
        public class TabSkin
        {
            public Sprite sprite;
            public SpriteState state;
        }

        [Header("Audio")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle muteToggle;

        [Header("Graphics")]
        [SerializeField] private OptionSelectorView fpsSelector;
        [SerializeField] private OptionSelectorView windowModeSelector;
        [SerializeField] private OptionSelectorView resolutionSelector;

        [Header("Gameplay")]
        [SerializeField] private Toggle screenShakeToggle;

        [Header("Tabs (nút tab và nội dung cùng thứ tự: Audio, Graphics, Gameplay)")]
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private GameObject[] tabContents;
        [SerializeField] private TabSkin activeTabSkin;
        [SerializeField] private TabSkin inactiveTabSkin;
        [SerializeField, Range(0f, 1f)] private float inactiveLabelAlpha = 0.7f;

        [Header("UI Button")]
        [SerializeField] private Button backBtn;
        [SerializeField] private Button btn_default;
        [SerializeField] private Button saveBtn;

        public Slider MasterSlider => masterSlider;
        public Slider MusicSlider => musicSlider;
        public Slider SFXSlider => sfxSlider;
        public Toggle MuteToggle => muteToggle;
        public OptionSelectorView FpsSelector => fpsSelector;
        public OptionSelectorView WindowModeSelector => windowModeSelector;
        public OptionSelectorView ResolutionSelector => resolutionSelector;
        public Toggle ScreenShakeToggle => screenShakeToggle;
        public Button[] TabButtons => tabButtons;
        public Button BackBtn => backBtn;
        public Button DefaultBtn => btn_default;
        public Button SaveBtn => saveBtn;

        public void SelectTab(int index)
        {
            for (int i = 0; i < tabContents.Length; i++)
                if (tabContents[i] != null) tabContents[i].SetActive(i == index);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                var button = tabButtons[i];
                if (button == null) continue;
                var skin = i == index ? activeTabSkin : inactiveTabSkin;
                if (button.targetGraphic is Image image && skin.sprite != null) image.sprite = skin.sprite;
                button.spriteState = skin.state;
                // Chữ của tab chưa chọn nhạt đi theo nền vàng nhạt.
                foreach (var label in button.GetComponentsInChildren<TMPro.TMP_Text>(true))
                    label.alpha = i == index ? 1f : inactiveLabelAlpha;
            }
        }
    }
}
