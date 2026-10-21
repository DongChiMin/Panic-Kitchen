using PanicKitchen.Data;
using PanicKitchen.Network.Core;
using UnityEngine;

namespace PanicKitchen.UI
{
    [RequireComponent(typeof(NetworkRolePanel))]
    public class NetworkRoleController : MonoBehaviour
    {
        [SerializeField] private NetworkRolePanel networkRolePanel;
        [SerializeField] private LevelIntroEvent _onStartLevelIntro;

        void Awake()
        {
            networkRolePanel.BtnStartHost.onClick.AddListener(StartHost);
            networkRolePanel.BtnStartClient.onClick.AddListener(StartClient);
            networkRolePanel.BtnStartServer.onClick.AddListener(StartServer);
        }

        private void StartHost()
        {
            NetworkRoleManager.Instance.StartHost(); 
            networkRolePanel.gameObject.SetActive(false);
            _onStartLevelIntro.Raise();
        }

        private void StartClient()
        {
            NetworkRoleManager.Instance.StartClient();
            networkRolePanel.gameObject.SetActive(false);
            _onStartLevelIntro.Raise();
        }

        private void StartServer()
        {
            NetworkRoleManager.Instance.StartServer();
            networkRolePanel.gameObject.SetActive(false);
        }

    }
}
