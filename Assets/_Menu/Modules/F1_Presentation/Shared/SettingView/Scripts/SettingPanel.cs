using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.UI
{
    public class SettingPanel : MonoBehaviour
    {
        [Header("UI Audio Controller")]
        [SerializeField] private TMP_Text title;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;

        [Header("UI Button")]
        [SerializeField] private Button backBtn;
        [SerializeField] private Button controlBtn;
        [SerializeField] private Button saveBtn;

        public Slider MusicSlider => musicSlider;
        public Slider SFXSlider => sfxSlider;
        public Button BackBtn => backBtn;
        public Button ControlBtn => controlBtn;
        public Button SaveBtn => saveBtn;
    }
}
