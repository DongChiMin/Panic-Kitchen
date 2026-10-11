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
            if (newValue)
            {
                Time.timeScale = 0f;
                _settingPanelOpenEvent.Raise();
            }
            else
            {
                Time.timeScale = 1f;
                _settingPanelCloseEvent.Raise();
            }
        }
    }
}
