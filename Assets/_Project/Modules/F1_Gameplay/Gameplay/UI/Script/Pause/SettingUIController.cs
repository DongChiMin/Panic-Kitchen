using DongChiMin.Shared;
using UnityEngine;
using PanicKitchen.Network.Gameplay;

namespace PanicKitchen.Gameplay.UI
{
    public class SettingUIController : MonoBehaviour
    {
        [SerializeField] private SettingPanelEvent _settingPanelRequestCloseEvent;
        [SerializeField] private SettingPanelEvent _settingPanelOpenEvent;
        [SerializeField] private SettingPanelEvent _settingPanelCloseEvent;
        [SerializeField] private SettingUIView _settingUIView;

        void OnEnable()
        {
            _settingUIView.ResumeButton.onClick.AddListener(HandleResumeButtonClicked);
            _settingPanelCloseEvent.Register(HandleClosePanel);
            _settingPanelOpenEvent.Register(HandleOpenPanel);
        }

        void OnDisable()
        {
            _settingUIView.ResumeButton.onClick.RemoveListener(HandleResumeButtonClicked);
            _settingPanelCloseEvent.Unregister(HandleOpenPanel);
            _settingPanelOpenEvent.Unregister(HandleClosePanel);
        }

        //Chỉ gửi request chứ không trực tiếp tắt
        private void HandleResumeButtonClicked()
        {
            _settingPanelRequestCloseEvent.Raise();
        }

        private void HandleClosePanel()
        {
            _settingUIView.Hide();
        }

        private void HandleOpenPanel()
        {
            _settingUIView.Show();
        }
    }
}
