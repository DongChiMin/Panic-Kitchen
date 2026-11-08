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
            if (_settingUIView.LeaveButton != null) _settingUIView.LeaveButton.onClick.AddListener(HandleLeaveButtonClicked);
            _settingPanelCloseEvent.Register(HandleClosePanel);
            _settingPanelOpenEvent.Register(HandleOpenPanel);
        }

        void OnDisable()
        {
            _settingUIView.ResumeButton.onClick.RemoveListener(HandleResumeButtonClicked);
            if (_settingUIView.LeaveButton != null) _settingUIView.LeaveButton.onClick.RemoveListener(HandleLeaveButtonClicked);
            _settingPanelCloseEvent.Unregister(HandleClosePanel);
            _settingPanelOpenEvent.Unregister(HandleOpenPanel);
            _isOpen = false;
        }

        // Esc mở menu tạm dừng. Đóng lại do EscapeCloseButton trên nút Resume (ưu tiên thấp hơn Settings/Confirm nên không đóng nhầm).
        // Màn tổng kết (level đã kết thúc) thì bỏ qua.
        void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || LevelEndController.HasLevelEnded) return;
            if (!_isOpen) _settingPanelRequestOpenEvent.Raise();
            // Esc lần sau đóng Pause, trừ khi đang có Settings/Confirm (priority > Resume) nằm trên: để chúng tự đóng trước.
            else if (!EscapeCloseButton.HasUsableAbove(ResumeEscPriority)) _settingPanelRequestCloseEvent.Raise();
        }

        private const int ResumeEscPriority = 5; // phải khớp EscapeCloseButton trên Btn_Resume (SettingPanel.prefab)

        private void HandleLeaveButtonClicked()
        {
            bool isHost = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
            ConfirmData.Ask("LEAVE GAME",
                isHost ? "You are the host. Leaving will end the game for everyone." : "Are you sure you want to leave this game?",
                GameSessionExit.Leave, "LEAVE");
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
