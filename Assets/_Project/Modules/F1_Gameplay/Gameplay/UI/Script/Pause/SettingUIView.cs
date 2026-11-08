using DongChiMin.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace PanicKitchen.Gameplay.UI
{
    public class SettingUIView : BasePanel
    {
        public Button ResumeButton => _resumeButton;
        public Button LeaveButton => _leaveButton;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private GameObject _settingPanel;
    }
}
