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
            if (_settingUIView.LeaveButton != null)
            {
                // Nút này chỉ mở hộp hỏi xác nhận: tiếng click thường; kèn phát ở nút xác nhận trong hộp thoại
                if (!_settingUIView.LeaveButton.TryGetComponent(out PanicKitchen.Feel.PlainClickSound _))
                    _settingUIView.LeaveButton.gameObject.AddComponent<PanicKitchen.Feel.PlainClickSound>();
                _settingUIView.LeaveButton.onClick.AddListener(HandleLeaveButtonClicked);
            }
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
            // Chỉ mở ở đây. Không đóng thêm lần nữa (EscapeCloseButton đã làm), và bỏ qua nếu chính lần Esc này vừa đóng panel
            // (EscapeCloseButton.Update có thể chạy trước script này trong cùng frame) — nếu không panel sẽ bật lại ngay.
            if (!_isOpen && _closedFrame != Time.frameCount) _settingPanelRequestOpenEvent.Raise();
        }

        private int _closedFrame = -1;

        private void HandleLeaveButtonClicked()
        {
            bool isHost = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
            var summary = LevelSummaryButtonController.Instance;
            if (isHost && summary != null)
            {
                // Host: cùng luồng với Return to Lobby ở màn tổng kết — cả phòng về lobby, không đóng phòng.
                ConfirmData.Ask("RETURN TO LOBBY", "Everyone will return to the lobby.", summary.ReturnToLobby, "RETURN");
                return;
            }
            if (!isHost) return; // client chỉ rời phòng được ở màn tổng kết (LevelSummaryButtonController)
            ConfirmData.Ask("LEAVE GAME", "Are you sure you want to leave this game?", GameSessionExit.Leave, "LEAVE");
        }

        //Chỉ gửi request chứ không trực tiếp tắt
        private void HandleResumeButtonClicked()
        {
            _settingPanelRequestCloseEvent.Raise();
        }

        private void HandleClosePanel()
        {
            _isOpen = false;
            _closedFrame = Time.frameCount;
            _settingUIView.Hide();
        }

        private void HandleOpenPanel()
        {
            _isOpen = true;
            // Host: nút này đưa cả phòng về lobby. Client không được rời phòng giữa trận: ẩn nút, chỉ rời ở màn tổng kết.
            if (_settingUIView.LeaveButton != null)
            {
                bool host = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
                _settingUIView.LeaveButton.gameObject.SetActive(host);
                var label = _settingUIView.LeaveButton.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (label != null) label.text = "Return to Lobby";
            }
            _settingUIView.Show();
        }
    }
}
