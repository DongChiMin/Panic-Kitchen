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
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();

            _settingPanelRequestOpenEvent.Unregister(RequestOpenServerRpc);
            _settingPanelRequestCloseEvent.Unregister(RequestCloseServerRpc);

            _isSettingPanelOpen.OnValueChanged -= HandleIsSettingPanelOpenChanged;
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
