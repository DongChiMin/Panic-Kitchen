using DongChiMin.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Menu.Presentation
{
    public class SettingPanel : BasePanel
    {
        [Header("UI Audio Controller")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;

        [Header("UI Button")]
        [SerializeField] private Button backBtn;
        [SerializeField] private Button btn_default;
        [SerializeField] private Button saveBtn;

        public Slider MusicSlider => musicSlider;
        public Slider SFXSlider => sfxSlider;
        public Button BackBtn => backBtn;
        public Button DefaultBtn => btn_default;
        public Button SaveBtn => saveBtn;
    }
}
