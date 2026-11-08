using DongChiMin.Shared;
using UnityEngine;
using PanicKitchen.Network.Gameplay;

namespace PanicKitchen.Gameplay.UI
{
    public class SettingUIController : MonoBehaviour
    {
        [SerializeField] private SettingPanelEvent _settingPanelRequestOpenEvent;
        [SerializeField] private SettingPanelEvent _settingPanelRequestCloseEvent;
        [SerializeField] private SettingPanelEvent _settingPanelOpenEvent;
        [SerializeField] private SettingPanelEvent _settingPanelCloseEvent;
        [SerializeField] private SettingUIView _settingUIView;

        private bool _isOpen;

        void OnEnable()
        {
            _settingUIView.ResumeButton.onClick.AddListener(HandleResumeButtonClicked);
            _settingPanelCloseEvent.Register(HandleClosePanel);
            _settingPanelOpenEvent.Register(HandleOpenPanel);
        }

        void OnDisable()
        {
            _settingUIView.ResumeButton.onClick.RemoveListener(HandleResumeButtonClicked);
            _settingPanelCloseEvent.Unregister(HandleClosePanel);
            _settingPanelOpenEvent.Unregister(HandleOpenPanel);
            _isOpen = false;
        }

        // Esc: mở menu tạm dừng, bấm lại để tiếp tục. Màn tổng kết (level đã kết thúc) thì bỏ qua.
        void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || LevelEndController.HasLevelEnded) return;
            if (_isOpen) _settingPanelRequestCloseEvent.Raise();
            else _settingPanelRequestOpenEvent.Raise();
        }

        //Chỉ gửi request chứ không trực tiếp tắt
        private void HandleResumeButtonClicked()
        {
            _settingPanelRequestCloseEvent.Raise();
        }

        private void HandleClosePanel()
        {
            _isOpen = false;
            _settingUIView.Hide();
        }

        private void HandleOpenPanel()
        {
            _isOpen = true;
            _settingUIView.Show();
        }
    }
}
