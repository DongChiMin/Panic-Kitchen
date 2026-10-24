using PanicKitchen.Data;
using PanicKitchen.Network.Core;
using PanicKitchen.Network.Gameplay;
using UnityEngine;

namespace PanicKitchen.UI
{
    [RequireComponent(typeof(NetworkRolePanel))]
    public class NetworkRoleController : MonoBehaviour
    {
        [SerializeField] private NetworkRolePanel networkRolePanel;
        [SerializeField] private LevelIntroEvent _onStartLevelIntro;
        [SerializeField] private GamePauseEvent _gamePauseEvent;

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
            _gamePauseEvent.Raise();
        }

        private void StartClient()
        {
            NetworkRoleManager.Instance.StartClient();
            networkRolePanel.gameObject.SetActive(false);
            _onStartLevelIntro.Raise();
            _gamePauseEvent.Raise();
        }

        private void StartServer()
        {
            NetworkRoleManager.Instance.StartServer();
            networkRolePanel.gameObject.SetActive(false);
            _gamePauseEvent.Raise();
        }

    }
}
