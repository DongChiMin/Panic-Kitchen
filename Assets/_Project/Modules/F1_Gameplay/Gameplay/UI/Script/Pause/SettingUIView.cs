using DongChiMin.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    public class SettingUIView : BasePanel
    {
        public Button ResumeButton => _resumeButton;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private GameObject _settingPanel;
    }
}
