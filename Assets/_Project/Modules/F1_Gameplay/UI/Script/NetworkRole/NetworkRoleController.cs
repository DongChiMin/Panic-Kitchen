using PanicKitchen.Network.Core;
using UnityEngine;

namespace PanicKitchen.UI
{
    [RequireComponent(typeof(NetworkRolePanel))]
    public class NetworkRoleController : MonoBehaviour
    {
        [SerializeField] private NetworkRolePanel networkRolePanel;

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
        }

        private void StartClient()
        {
            NetworkRoleManager.Instance.StartClient();
            networkRolePanel.gameObject.SetActive(false);
        }

        private void StartServer()
        {
            NetworkRoleManager.Instance.StartServer();
            networkRolePanel.gameObject.SetActive(false);
        }

    }
}
