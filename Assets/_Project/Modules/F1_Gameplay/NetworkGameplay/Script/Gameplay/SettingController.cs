using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    public class SettingController : NetworkBehaviour
    {
        [SerializeField] private SettingPanelEvent _settingPanelRequestOpenEvent;
        [SerializeField] private SettingPanelEvent _settingPanelRequestCloseEvent;
        [SerializeField] private SettingPanelEvent _settingPanelOpenEvent;
        [SerializeField] private SettingPanelEvent _settingPanelCloseEvent;
        [SerializeField] private GamePauseEvent _gamePauseEvent;
        [SerializeField] private GamePauseEvent _gameResumeEvent;

        private NetworkVariable<bool> _isSettingPanelOpen = new NetworkVariable<bool>(false);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _settingPanelRequestOpenEvent.Register(RequestOpenServerRpc);
            _settingPanelRequestCloseEvent.Register(RequestCloseServerRpc);

            _isSettingPanelOpen.OnValueChanged += HandleIsSettingPanelOpenChanged;

            if (IsServer)
            {
                _subscribedManager = NetworkManager;
                _subscribedManager.OnClientDisconnectCallback += HandleClientDisconnected;
            }
        }

        // NetworkManager sống qua scene: nếu không gỡ callback (despawn lúc shutdown / scene bị huỷ ngoài Netcode)
        // thì lần kick/rời phòng sau ở lobby sẽ gọi vào SettingController đã huỷ → NRE khi gửi ClientRpc.
        private NetworkManager _subscribedManager;

        private void UnsubscribeDisconnect()
        {
            if (_subscribedManager != null) _subscribedManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            _subscribedManager = null;
        }

        // Đổi scene: Netcode không gọi OnNetworkDespawn cho component nằm trước NetworkObject → controller cũ vẫn gửi ServerRpc
        // với NetworkObjectId đã bị cấp lại cho object khác ở ván sau.
        private void UnregisterPanelRequests()
        {
            if (_settingPanelRequestOpenEvent != null) _settingPanelRequestOpenEvent.Unregister(RequestOpenServerRpc);
            if (_settingPanelRequestCloseEvent != null) _settingPanelRequestCloseEvent.Unregister(RequestCloseServerRpc);
        }

        public override void OnDestroy()
        {
            UnsubscribeDisconnect();
            UnregisterPanelRequests();
            base.OnDestroy();
        }

        // Người rời game: báo toast cho những người còn lại và nhả pause (nếu họ đang là người mở panel thì cả phòng sẽ kẹt pause).
        private void HandleClientDisconnected(ulong clientId)
        {
            if (this == null || NetworkObject == null) { UnsubscribeDisconnect(); return; }
            if (clientId == NetworkManager.ServerClientId || !IsSpawned || NetworkManager.ShutdownInProgress) return; // host đóng phòng: client tự nhận ServerNotification

            _isSettingPanelOpen.Value = false;

            string playerName = DongChiMin.Shared.GameplaySessionData.Snapshot != null &&
                                DongChiMin.Shared.GameplaySessionData.Snapshot.TryGetPlayer(clientId, out var player) &&
                                !string.IsNullOrEmpty(player.PlayerName)
                ? player.PlayerName
                : "A player";
            PlayerLeftClientRpc(playerName);
        }

        [ClientRpc]
        private void PlayerLeftClientRpc(string playerName)
        {
            DongChiMin.Shared.ToastData.Show($"{playerName} left the game");
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            UnregisterPanelRequests();

            _isSettingPanelOpen.OnValueChanged -= HandleIsSettingPanelOpenChanged;

            UnsubscribeDisconnect();
        }

        [ServerRpc (RequireOwnership = false)]
        private void RequestOpenServerRpc()
        {
            _isSettingPanelOpen.Value = true;
        }

        [ServerRpc (RequireOwnership = false)]
        private void RequestCloseServerRpc()
        {
            _isSettingPanelOpen.Value = false;
        }

        private void HandleIsSettingPanelOpenChanged(bool previousValue, bool newValue)
        {
            // NetworkVariable đã replicate tới mọi máy, nên pause/resume phải bắn ở đây
            // để cả server lẫn client cùng dừng. Trước đây Raise nằm trong ServerRpc nên client không bao giờ nhận được.
            if (newValue)
            {
                _gamePauseEvent.Raise();
                _settingPanelOpenEvent.Raise();
            }
            else
            {
                // Level đã kết thúc thì không cho resume nữa — đang ở màn tổng kết.
                if (LevelEndController.HasLevelEnded)
                {
                    _settingPanelCloseEvent.Raise();
                    return;
                }
                _gameResumeEvent.Raise();
                _settingPanelCloseEvent.Raise();
            }
        }
    }
}
